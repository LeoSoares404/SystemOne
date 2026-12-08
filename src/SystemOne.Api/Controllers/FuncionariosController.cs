using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using SystemOne.Api.Arquivos;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Funcionarios;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Funcionarios;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

[ApiController]
[Route("api/funcionarios")]
[Permissao(Permissoes.FuncionariosVer)]
public partial class FuncionariosController(SystemOneDbContext db, ArquivoService arquivos, AcessoAtual acesso) : ControllerBase
{
    [GeneratedRegex(@"^[0-9X.\-]{4,20}$")] private static partial Regex RgValido();
    [GeneratedRegex(@"^[A-Z][A-Z/ \-]{1,19}$")] private static partial Regex OrgaoValido();
    [GeneratedRegex(@"\d")] private static partial Regex TemDigito();

    private Task<bool> VerRemuneracao() => acesso.PodeAsync(Permissoes.FuncionariosSalarios);

    // ===================== LISTAGEM =====================

    /// <param name="situacao">ativos (padrão), desligados ou todos.</param>
    [HttpGet]
    public async Task<FuncionarioListaResponse> Listar(string? busca, string situacao = "ativos")
    {
        var query = db.Funcionarios.AsNoTracking().AsQueryable();

        if (situacao == "ativos") query = query.Where(f => f.DataDesligamento == null);
        else if (situacao == "desligados") query = query.Where(f => f.DataDesligamento != null);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var padrao = $"%{busca.Trim()}%";
            var digitos = DocumentoBr.SoDigitos(busca) ?? "";
            var buscarDigitos = digitos.Length >= 3;
            query = query.Where(f =>
                EF.Functions.ILike(f.Nome, padrao) ||
                (f.Cargo != null && EF.Functions.ILike(f.Cargo, padrao)) ||
                (buscarDigitos && ((f.Cpf != null && f.Cpf.Contains(digitos)) || (f.Celular != null && f.Celular.Contains(digitos)))));
        }

        var verRemuneracao = await VerRemuneracao();
        var itens = await query
            .OrderBy(f => f.Nome)
            .Select(f => new FuncionarioListaItem(
                f.Id, f.Nome, f.Cargo, f.Celular, f.DataAdmissao, f.DataDesligamento == null,
                verRemuneracao ? (TipoComissao?)f.TipoComissao : null,
                verRemuneracao ? f.ValorComissao : null))
            .ToListAsync();

        return new FuncionarioListaResponse(itens, itens.Count, await db.Funcionarios.CountAsync(f => f.DataDesligamento == null));
    }

    // ===================== DETALHE / CRIAR / EDITAR / EXCLUIR =====================

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FuncionarioDetalheResponse>> Obter(Guid id)
    {
        var f = await CarregarCompleto(id);
        return f is null ? NotFound() : await Detalhe(f);
    }

    [HttpPost]
    [Permissao(Permissoes.FuncionariosEditar)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> Criar(FuncionarioForm form)
    {
        var f = new Funcionario { Nome = form.Nome };
        Aplicar(form, f, await VerRemuneracao());
        if (!await Validar(f, null)) return ValidationProblem(ModelState);

        db.Funcionarios.Add(f);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Obter), new { id = f.Id }, await Detalhe((await CarregarCompleto(f.Id))!));
    }

    [HttpPut("{id:guid}")]
    [Permissao(Permissoes.FuncionariosEditar)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> Editar(Guid id, FuncionarioForm form)
    {
        var f = await db.Funcionarios.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();

        Aplicar(form, f, await VerRemuneracao());
        if (!await Validar(f, id)) return ValidationProblem(ModelState);

        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    [HttpDelete("{id:guid}")]
    [Permissao(Permissoes.FuncionariosEditar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var f = await db.Funcionarios.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();

        // Quando existir o módulo de vendas: funcionário com venda não é excluído, é desligado.
        db.Funcionarios.Remove(f); // soft delete
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== FÉRIAS =====================

    [HttpPost("{id:guid}/ferias")]
    [Permissao(Permissoes.FuncionariosEditar)]
    [Permissao(Permissoes.FuncionariosSalarios)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> AdicionarFerias(Guid id, FeriasForm form)
    {
        var f = await db.Funcionarios.Include(x => x.Ferias).FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();

        var inicio = form.Inicio!.Value;
        var fim = form.Fim!.Value;
        if (fim < inicio)
            return BadRequest(new { mensagem = "O fim das férias não pode ser antes do início." });
        if (fim.DayNumber - inicio.DayNumber + 1 > 60)
            return BadRequest(new { mensagem = "Um período de férias não pode passar de 60 dias." });
        if (f.Ferias.Any(x => !x.Excluido && inicio <= x.Fim && fim >= x.Inicio))
            return BadRequest(new { mensagem = "Este período se sobrepõe a férias já lançadas." });

        db.FeriasFuncionarios.Add(new FeriasFuncionario
        {
            FuncionarioId = id,
            Inicio = inicio,
            Fim = fim,
            Observacao = string.IsNullOrWhiteSpace(form.Observacao) ? null : form.Observacao.Trim()
        });
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    [HttpDelete("{id:guid}/ferias/{feriasId:guid}")]
    [Permissao(Permissoes.FuncionariosEditar)]
    [Permissao(Permissoes.FuncionariosSalarios)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> RemoverFerias(Guid id, Guid feriasId)
    {
        var ferias = await db.FeriasFuncionarios.FirstOrDefaultAsync(x => x.Id == feriasId && x.FuncionarioId == id);
        if (ferias is null) return NotFound();
        db.FeriasFuncionarios.Remove(ferias);
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    // ===================== DOCUMENTOS =====================

    [HttpPost("{id:guid}/documentos")]
    [Permissao(Permissoes.FuncionariosEditar)]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 16 * 1024 * 1024)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> EnviarDocumento(
        Guid id, IFormFile arquivo, [FromForm] TipoDocumentoFuncionario tipo, [FromForm] string? descricao)
    {
        if (!await db.Funcionarios.AnyAsync(x => x.Id == id)) return NotFound();

        var resultado = await arquivos.ReceberAsync(arquivo, User);
        if (resultado.Erro is not null) return BadRequest(new { mensagem = resultado.Erro });

        db.FuncionarioDocumentos.Add(new FuncionarioDocumento
        {
            FuncionarioId = id,
            ArquivoId = resultado.Arquivo!.Id,
            Arquivo = resultado.Arquivo,
            Tipo = tipo,
            Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim()[..Math.Min(descricao.Trim().Length, 150)]
        });
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    [HttpGet("{id:guid}/documentos/{documentoId:guid}")]
    public async Task<IActionResult> AbrirDocumento(Guid id, Guid documentoId, bool baixar = false)
    {
        var doc = await db.FuncionarioDocumentos.Include(d => d.Arquivo)
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.FuncionarioId == id);
        if (doc is null) return NotFound();

        var conteudo = await arquivos.AbrirAsync(doc.Arquivo);
        if (conteudo is null) return NotFound();

        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.CacheControl] = "private, no-store";
        if (baixar) return File(conteudo, doc.Arquivo.TipoConteudo, doc.Arquivo.NomeOriginal);

        var disposicao = new ContentDispositionHeaderValue("inline");
        disposicao.SetHttpFileName(doc.Arquivo.NomeOriginal);
        Response.Headers[HeaderNames.ContentDisposition] = disposicao.ToString();
        return File(conteudo, doc.Arquivo.TipoConteudo);
    }

    [HttpDelete("{id:guid}/documentos/{documentoId:guid}")]
    [Permissao(Permissoes.FuncionariosEditar)]
    public async Task<ActionResult<FuncionarioDetalheResponse>> RemoverDocumento(Guid id, Guid documentoId)
    {
        var doc = await db.FuncionarioDocumentos.Include(d => d.Arquivo)
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.FuncionarioId == id);
        if (doc is null) return NotFound();

        db.FuncionarioDocumentos.Remove(doc);
        db.Arquivos.Remove(doc.Arquivo);
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    // ===================== AUXILIARES =====================

    private Task<Funcionario?> CarregarCompleto(Guid id) =>
        db.Funcionarios
            .Include(f => f.Ferias)
            .Include(f => f.Documentos).ThenInclude(d => d.Arquivo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == id);

    private static void Aplicar(FuncionarioForm form, Funcionario f, bool podeRemuneracao)
    {
        static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        f.Nome = form.Nome;
        f.Cpf = form.Cpf;
        f.Rg = L(form.Rg);
        f.RgOrgaoEmissor = L(form.RgOrgaoEmissor);
        f.DataNascimento = form.DataNascimento;
        f.Celular = form.Celular;
        f.Email = form.Email;
        var e = form.Endereco ?? new Endereco();
        f.Endereco.Cep = e.Cep;
        f.Endereco.Logradouro = L(e.Logradouro);
        f.Endereco.Numero = L(e.Numero);
        f.Endereco.Complemento = L(e.Complemento);
        f.Endereco.Bairro = L(e.Bairro);
        f.Endereco.Cidade = L(e.Cidade);
        f.Endereco.Uf = L(e.Uf);
        f.Cargo = L(form.Cargo);
        f.DataAdmissao = form.DataAdmissao;
        f.DataDesligamento = form.DataDesligamento;
        f.Pis = form.Pis;
        f.CtpsNumero = L(form.CtpsNumero);
        f.CtpsSerie = L(form.CtpsSerie);
        f.Observacoes = L(form.Observacoes);

        // Sem permissão: a tela nem mostra esses campos, então NÃO mexemos neles
        // (senão quem não vê o salário apagaria o salário ao salvar).
        if (podeRemuneracao)
        {
            f.SalarioFixo = form.SalarioFixo;
            f.TipoComissao = form.TipoComissao;
            f.ValorComissao = form.ValorComissao;
            f.ChavePix = L(form.ChavePix);
            f.Banco = L(form.Banco);
            f.Agencia = L(form.Agencia);
            f.Conta = L(form.Conta);
        }

        f.Normalizar();
    }

    private async Task<bool> Validar(Funcionario f, Guid? idAtual)
    {
        if (string.IsNullOrWhiteSpace(f.Nome)) ModelState.AddModelError(nameof(f.Nome), "Informe o nome.");
        else if (TemDigito().IsMatch(f.Nome)) ModelState.AddModelError(nameof(f.Nome), "O nome não pode ter números.");

        if (f.Cpf is not null)
        {
            if (!DocumentoBr.CpfValido(f.Cpf))
                ModelState.AddModelError(nameof(f.Cpf), "CPF inválido. Confira os números.");
            else
            {
                var existente = await db.Funcionarios.Where(x => x.Cpf == f.Cpf && x.Id != idAtual).Select(x => x.Nome).FirstOrDefaultAsync();
                if (existente is not null)
                    ModelState.AddModelError(nameof(f.Cpf), $"Já existe um funcionário com este CPF: {existente}.");
            }
        }

        if (f.Rg is not null && !RgValido().IsMatch(f.Rg))
            ModelState.AddModelError(nameof(f.Rg), "RG inválido: use só números (pode terminar com X).");
        if (f.RgOrgaoEmissor is not null && !OrgaoValido().IsMatch(f.RgOrgaoEmissor))
            ModelState.AddModelError(nameof(f.RgOrgaoEmissor), "Órgão emissor: use letras, como SSP/MS.");
        if (f.Pis is not null && f.Pis.Length != 11)
            ModelState.AddModelError(nameof(f.Pis), "O PIS deve ter 11 dígitos.");

        var hoje = Relogio.Hoje();
        if (f.DataNascimento > hoje) ModelState.AddModelError(nameof(f.DataNascimento), "A data de nascimento não pode ser no futuro.");
        if (f.DataDesligamento is not null && f.DataAdmissao is not null && f.DataDesligamento < f.DataAdmissao)
            ModelState.AddModelError(nameof(f.DataDesligamento), "O desligamento não pode ser antes da admissão.");

        if (f.TipoComissao == TipoComissao.Percentual && f.ValorComissao is > 100)
            ModelState.AddModelError(nameof(f.ValorComissao), "A comissão em % deve ficar entre 0 e 100.");
        if (f.TipoComissao != TipoComissao.Nenhuma && f.ValorComissao is null)
            ModelState.AddModelError(nameof(f.ValorComissao), "Informe o valor da comissão.");

        return ModelState.IsValid;
    }

    private async Task<FuncionarioDetalheResponse> Detalhe(Funcionario f)
    {
        var verRemuneracao = await VerRemuneracao();
        return new FuncionarioDetalheResponse
        {
            Id = f.Id,
            CriadoEm = f.CriadoEm,
            Ativo = f.Ativo,
            PodeVerRemuneracao = verRemuneracao,
            Nome = f.Nome,
            Cpf = f.Cpf,
            Rg = f.Rg,
            RgOrgaoEmissor = f.RgOrgaoEmissor,
            DataNascimento = f.DataNascimento,
            Celular = f.Celular,
            Email = f.Email,
            Endereco = f.Endereco,
            Cargo = f.Cargo,
            DataAdmissao = f.DataAdmissao,
            DataDesligamento = f.DataDesligamento,
            Pis = f.Pis,
            CtpsNumero = f.CtpsNumero,
            CtpsSerie = f.CtpsSerie,
            Observacoes = f.Observacoes,

            SalarioFixo = verRemuneracao ? f.SalarioFixo : null,
            TipoComissao = verRemuneracao ? f.TipoComissao : TipoComissao.Nenhuma,
            ValorComissao = verRemuneracao ? f.ValorComissao : null,
            ChavePix = verRemuneracao ? f.ChavePix : null,
            Banco = verRemuneracao ? f.Banco : null,
            Agencia = verRemuneracao ? f.Agencia : null,
            Conta = verRemuneracao ? f.Conta : null,
            Ferias = !verRemuneracao ? [] : f.Ferias
                .Where(x => !x.Excluido)
                .OrderByDescending(x => x.Inicio)
                .Select(x => new FeriasResponse(x.Id, x.Inicio, x.Fim, x.Dias, x.Observacao))
                .ToList(),

            Documentos = f.Documentos
                .Where(d => !d.Excluido)
                .OrderByDescending(d => d.CriadoEm)
                .Select(d => new DocumentoFuncionarioResponse(
                    d.Id, d.Tipo, d.Descricao, d.Arquivo.NomeOriginal, d.Arquivo.TipoConteudo,
                    d.Arquivo.TamanhoBytes, d.CriadoEm, d.Arquivo.EnviadoPorNome))
                .ToList()
        };
    }
}
