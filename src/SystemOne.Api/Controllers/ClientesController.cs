using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using SystemOne.Api.Arquivos;
using SystemOne.Api.Clientes;
using SystemOne.Domain.Clientes;
using SystemOne.Domain.Comum;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/clientes")]
public class ClientesController(SystemOneDbContext db, ArquivoService arquivos) : ControllerBase
{
    // ===================== LISTAGEM =====================

    /// <param name="busca">Nome, CPF/CNPJ, telefone ou e-mail.</param>
    [HttpGet]
    public async Task<ActionResult<ClienteListaResponse>> Listar(string? busca, int pagina = 1, int tamanhoPagina = 50)
    {
        pagina = Math.Max(1, pagina);
        tamanhoPagina = Math.Clamp(tamanhoPagina, 1, 100);

        var query = db.Clientes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            var padrao = $"%{termo}%";
            var digitos = DocumentoBr.SoDigitos(termo) ?? "";
            var buscarDigitos = digitos.Length >= 3; // evita "1" encontrar meio cadastro

            query = query.Where(c =>
                EF.Functions.ILike(c.Nome, padrao) ||
                (c.NomeFantasia != null && EF.Functions.ILike(c.NomeFantasia, padrao)) ||
                (c.Email != null && EF.Functions.ILike(c.Email, padrao)) ||
                (buscarDigitos && (
                    (c.CpfCnpj != null && c.CpfCnpj.Contains(digitos)) ||
                    (c.Celular != null && c.Celular.Contains(digitos)) ||
                    (c.TelefoneFixo != null && c.TelefoneFixo.Contains(digitos)))));
        }

        var total = await query.CountAsync();
        var itens = await query
            .OrderBy(c => c.Nome)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .Select(c => new ClienteListaItem(
                c.Id, c.TipoPessoa, c.Nome, c.CpfCnpj, c.Celular, c.Endereco.Cidade, c.Endereco.Uf, c.CriadoEm))
            .ToListAsync();

        return new ClienteListaResponse(itens, total, pagina, tamanhoPagina);
    }

    // ===================== DETALHE =====================

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClienteDetalheResponse>> Obter(Guid id)
    {
        var cliente = await CarregarCompleto(id);
        return cliente is null ? NotFound() : ParaDetalhe(cliente);
    }

    // ===================== CRIAR / EDITAR / EXCLUIR =====================

    [HttpPost]
    public async Task<ActionResult<ClienteDetalheResponse>> Criar(ClienteForm form)
    {
        var cliente = new Cliente { Nome = form.Nome };
        Aplicar(form, cliente);

        if (!await Validar(cliente, idAtual: null))
            return ValidationProblem(ModelState);

        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Obter), new { id = cliente.Id }, ParaDetalhe((await CarregarCompleto(cliente.Id))!));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ClienteDetalheResponse>> Editar(Guid id, ClienteForm form)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();

        Aplicar(form, cliente);
        if (!await Validar(cliente, idAtual: id))
            return ValidationProblem(ModelState);

        await db.SaveChangesAsync();
        return ParaDetalhe((await CarregarCompleto(id))!);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();

        // Quando existir o módulo de vendas: bloquear exclusão de cliente com venda.
        db.Clientes.Remove(cliente); // soft delete
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== DOCUMENTOS =====================

    [HttpPost("{id:guid}/documentos")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 16 * 1024 * 1024)]
    public async Task<ActionResult<ClienteDetalheResponse>> EnviarDocumento(
        Guid id, IFormFile arquivo, [FromForm] TipoDocumentoCliente tipo, [FromForm] string? descricao)
    {
        if (!await db.Clientes.AnyAsync(c => c.Id == id)) return NotFound();

        var resultado = await arquivos.ReceberAsync(arquivo, User);
        if (resultado.Erro is not null)
            return BadRequest(new { mensagem = resultado.Erro });

        db.ClienteDocumentos.Add(new ClienteDocumento
        {
            ClienteId = id,
            ArquivoId = resultado.Arquivo!.Id,
            Arquivo = resultado.Arquivo,
            Tipo = tipo,
            Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim()[..Math.Min(descricao.Trim().Length, 150)]
        });

        await db.SaveChangesAsync();
        return ParaDetalhe((await CarregarCompleto(id))!);
    }

    [HttpGet("{id:guid}/documentos/{documentoId:guid}")]
    public async Task<IActionResult> AbrirDocumento(Guid id, Guid documentoId, bool baixar = false)
    {
        var documento = await db.ClienteDocumentos
            .Include(d => d.Arquivo)
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.ClienteId == id);
        if (documento is null) return NotFound();

        var conteudo = await arquivos.AbrirAsync(documento.Arquivo);
        if (conteudo is null) return NotFound();

        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.CacheControl] = "private, no-store";

        if (baixar)
            return File(conteudo, documento.Arquivo.TipoConteudo, documento.Arquivo.NomeOriginal);

        var disposicao = new ContentDispositionHeaderValue("inline");
        disposicao.SetHttpFileName(documento.Arquivo.NomeOriginal);
        Response.Headers[HeaderNames.ContentDisposition] = disposicao.ToString();
        return File(conteudo, documento.Arquivo.TipoConteudo);
    }

    [HttpDelete("{id:guid}/documentos/{documentoId:guid}")]
    public async Task<ActionResult<ClienteDetalheResponse>> RemoverDocumento(Guid id, Guid documentoId)
    {
        var documento = await db.ClienteDocumentos
            .Include(d => d.Arquivo)
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.ClienteId == id);
        if (documento is null) return NotFound();

        db.ClienteDocumentos.Remove(documento); // soft delete: o arquivo continua guardado
        db.Arquivos.Remove(documento.Arquivo);
        await db.SaveChangesAsync();
        return ParaDetalhe((await CarregarCompleto(id))!);
    }

    // ===================== AUXILIARES =====================

    private Task<Cliente?> CarregarCompleto(Guid id) =>
        db.Clientes
            .Include(c => c.Documentos).ThenInclude(d => d.Arquivo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id);

    private static void Aplicar(ClienteForm f, Cliente c)
    {
        static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        c.TipoPessoa = f.TipoPessoa;
        c.Nome = f.Nome;
        c.NomeFantasia = L(f.NomeFantasia);
        c.CpfCnpj = f.CpfCnpj;
        c.Rg = L(f.Rg);
        c.RgOrgaoEmissor = L(f.RgOrgaoEmissor);
        c.RgDataEmissao = f.RgDataEmissao;
        c.CnhNumero = L(f.CnhNumero);
        c.CnhCategoria = L(f.CnhCategoria);
        c.InscricaoEstadual = L(f.InscricaoEstadual);
        c.DataNascimento = f.DataNascimento;
        c.Sexo = f.Sexo;
        c.EstadoCivil = f.EstadoCivil;
        c.Profissao = L(f.Profissao);
        c.Nacionalidade = L(f.Nacionalidade);
        c.Naturalidade = L(f.Naturalidade);
        c.NomeMae = L(f.NomeMae);
        c.NomePai = L(f.NomePai);
        c.Celular = f.Celular;
        c.TelefoneFixo = f.TelefoneFixo;
        c.TelefoneComercial = f.TelefoneComercial;
        c.Email = f.Email;
        c.ChavePix = L(f.ChavePix);
        c.Observacoes = L(f.Observacoes);

        // Endereço e ficha: copia campo a campo (o EF acompanha melhor do que trocar o objeto).
        var e = f.Endereco ?? new Endereco();
        c.Endereco.Cep = e.Cep;
        c.Endereco.Logradouro = L(e.Logradouro);
        c.Endereco.Numero = L(e.Numero);
        c.Endereco.Complemento = L(e.Complemento);
        c.Endereco.Bairro = L(e.Bairro);
        c.Endereco.Cidade = L(e.Cidade);
        c.Endereco.Uf = L(e.Uf);

        var fi = f.Ficha ?? new FichaFinanciamento();
        c.Ficha = new FichaFinanciamento
        {
            EmpresaTrabalho = L(fi.EmpresaTrabalho),
            EmpresaCnpj = fi.EmpresaCnpj,
            EmpresaTelefone = L(fi.EmpresaTelefone),
            Cargo = L(fi.Cargo),
            DataAdmissao = fi.DataAdmissao,
            RendaMensal = fi.RendaMensal,
            OutrasRendas = fi.OutrasRendas,
            OutrasRendasOrigem = L(fi.OutrasRendasOrigem),
            TipoResidencia = fi.TipoResidencia,
            TempoResidencia = L(fi.TempoResidencia),
            Conjuge = new Conjuge
            {
                Nome = L(fi.Conjuge?.Nome),
                Cpf = fi.Conjuge?.Cpf,
                DataNascimento = fi.Conjuge?.DataNascimento,
                Celular = fi.Conjuge?.Celular,
                EmpresaTrabalho = L(fi.Conjuge?.EmpresaTrabalho),
                Renda = fi.Conjuge?.Renda
            },
            Referencias = (fi.Referencias ?? [])
                .Take(10)
                .Select(r => new Referencia { Tipo = r.Tipo, Nome = r.Nome ?? "", Telefone = L(r.Telefone) })
                .ToList()
        };

        c.Normalizar();
    }

    private async Task<bool> Validar(Cliente c, Guid? idAtual)
    {
        if (string.IsNullOrWhiteSpace(c.Nome))
            ModelState.AddModelError(nameof(c.Nome), "Informe o nome.");

        if (c.CpfCnpj is not null)
        {
            var valido = c.TipoPessoa == TipoPessoa.Fisica
                ? DocumentoBr.CpfValido(c.CpfCnpj)
                : DocumentoBr.CnpjValido(c.CpfCnpj);

            if (!valido)
            {
                ModelState.AddModelError(nameof(c.CpfCnpj),
                    c.TipoPessoa == TipoPessoa.Fisica ? "CPF inválido. Confira os números." : "CNPJ inválido. Confira os números.");
            }
            else
            {
                var existente = await db.Clientes
                    .Where(x => x.CpfCnpj == c.CpfCnpj && x.Id != idAtual)
                    .Select(x => x.Nome)
                    .FirstOrDefaultAsync();

                if (existente is not null)
                    ModelState.AddModelError(nameof(c.CpfCnpj),
                        $"Já existe um cliente com este {(c.TipoPessoa == TipoPessoa.Fisica ? "CPF" : "CNPJ")}: {existente}.");
            }
        }

        if (c.Ficha.Conjuge.Cpf is not null && !DocumentoBr.CpfValido(c.Ficha.Conjuge.Cpf))
            ModelState.AddModelError("Ficha.Conjuge.Cpf", "CPF do cônjuge inválido.");

        if (c.Endereco.Uf is { Length: > 0 and not 2 })
            ModelState.AddModelError("Endereco.Uf", "UF deve ter 2 letras.");

        return ModelState.IsValid;
    }

    private static ClienteDetalheResponse ParaDetalhe(Cliente c) => new()
    {
        Id = c.Id,
        CriadoEm = c.CriadoEm,
        TipoPessoa = c.TipoPessoa,
        Nome = c.Nome,
        NomeFantasia = c.NomeFantasia,
        CpfCnpj = c.CpfCnpj,
        Rg = c.Rg,
        RgOrgaoEmissor = c.RgOrgaoEmissor,
        RgDataEmissao = c.RgDataEmissao,
        CnhNumero = c.CnhNumero,
        CnhCategoria = c.CnhCategoria,
        InscricaoEstadual = c.InscricaoEstadual,
        DataNascimento = c.DataNascimento,
        Sexo = c.Sexo,
        EstadoCivil = c.EstadoCivil,
        Profissao = c.Profissao,
        Nacionalidade = c.Nacionalidade,
        Naturalidade = c.Naturalidade,
        NomeMae = c.NomeMae,
        NomePai = c.NomePai,
        Celular = c.Celular,
        TelefoneFixo = c.TelefoneFixo,
        TelefoneComercial = c.TelefoneComercial,
        Email = c.Email,
        Endereco = c.Endereco,
        ChavePix = c.ChavePix,
        Observacoes = c.Observacoes,
        Ficha = c.Ficha,
        Documentos = c.Documentos
            .Where(d => !d.Excluido)
            .OrderByDescending(d => d.CriadoEm)
            .Select(d => new DocumentoClienteResponse(
                d.Id, d.Tipo, d.Descricao, d.Arquivo.NomeOriginal, d.Arquivo.TipoConteudo,
                d.Arquivo.TamanhoBytes, d.CriadoEm, d.Arquivo.EnviadoPorNome))
            .ToList()
    };
}
