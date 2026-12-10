using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using SystemOne.Api.Arquivos;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Financeiro;
using SystemOne.Api.Veiculos;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/veiculos")]
[Permissao(Permissoes.EstoqueVer)]
public partial class VeiculosController(SystemOneDbContext db, ArquivoService arquivos, AcessoAtual acesso, SincronizadorFinanceiro financeiro) : ControllerBase
{
    // Placa antiga (ABC1234) ou Mercosul (ABC1D23), já sem hífen e em maiúsculas.
    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$")]
    private static partial Regex PlacaValida();

    // ===================== LISTAGEM =====================

    /// <param name="busca">Procura em placa, chassi, marca, modelo e proprietário anterior.</param>
    /// <param name="status">Filtra por status. Sem filtro: mostra os que estão na loja (disponível e em negociação).</param>
    /// <param name="operacao">Próprio ou Consignado.</param>
    /// <param name="todos">true = inclui vendidos e devolvidos.</param>
    [HttpGet]
    public async Task<ActionResult<VeiculoListaResponse>> Listar(
        string? busca, StatusVeiculo? status, OperacaoVeiculo? operacao, bool todos = false, Guid? empresaId = null)
    {
        // Estoque compartilhado: mostra os carros de todas as empresas da loja (filtro opcional por empresa)
        var query = db.Veiculos.AsNoTracking().AsQueryable();
        if (empresaId is not null) query = query.Where(v => v.EmpresaId == empresaId);

        if (status is not null)
            query = query.Where(v => v.Status == status);
        else if (!todos)
            query = query.Where(v => v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado);

        if (operacao is not null)
            query = query.Where(v => v.Operacao == operacao);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            var codigo = new string(termo.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var padrao = $"%{termo}%";

            query = query.Where(v =>
                (codigo.Length > 0 && v.Placa != null && v.Placa.Contains(codigo)) ||
                (codigo.Length > 0 && v.Chassi != null && v.Chassi.Contains(codigo)) ||
                EF.Functions.ILike(v.Marca, padrao) ||
                EF.Functions.ILike(v.Modelo, padrao) ||
                (v.ProprietarioAnteriorNome != null && EF.Functions.ILike(v.ProprietarioAnteriorNome, padrao)));
        }

        // Busca os carros já com a soma das despesas da loja (uma consulta só no banco).
        var linhas = await query
            .OrderByDescending(v => v.DataEntrada)
            .ThenBy(v => v.Modelo)
            .Select(v => new
            {
                Veiculo = v,
                DespesasLoja = v.Despesas
                    .Where(d => d.Pagador == PagadorDespesa.Loja)
                    .Sum(d => (decimal?)d.Valor) ?? 0
            })
            .ToListAsync();

        var hoje = Relogio.Hoje();
        var verCustos = await acesso.PodeAsync(Permissoes.EstoqueCustos);
        var lojaId = (await acesso.ObterAsync())!.LojaId!.Value;
        var margem = await db.Lojas.AsNoTracking().Where(x => x.Id == lojaId)
            .Select(x => x.MargemDesejadaPercentual).FirstAsync();
        var empresas = await db.Empresas.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Nome);
        var itens = linhas.Select(l =>
        {
            var v = l.Veiculo;
            var custo = (v.Operacao == OperacaoVeiculo.Proprio ? v.PrecoCompra ?? 0 : 0) + l.DespesasLoja;
            decimal? lucro = v.PrecoVenda is not { } venda ? null
                : v.Operacao == OperacaoVeiculo.Consignado ? venda * (v.ComissaoLojaPercentual ?? 0) / 100m - l.DespesasLoja
                : v.PrecoCompra is null ? null
                : venda - custo;

            return new VeiculoListaItem(
                v.Id, v.Operacao, v.Status, v.Tipo, v.Marca, v.Modelo, v.AnoFormatado, v.Placa, v.Cor, v.Km,
                v.PrecoVenda, verCustos ? custo : null, verCustos ? lucro : null, v.DiasEmEstoque(hoje), v.DataEntrada,
                v.ValorFipe, verCustos ? Veiculo.PrecoSugerido(v.Operacao, v.PrecoCompra, custo, margem) : null,
                v.EmpresaId, v.EmpresaId is { } e ? empresas.GetValueOrDefault(e) : null);
        }).ToList();

        return new VeiculoListaResponse(
            itens,
            itens.Count,
            itens.Sum(i => i.PrecoVenda ?? 0),
            verCustos ? itens.Sum(i => i.CustoTotal ?? 0) : null,
            verCustos ? margem : null);
    }

    // ===================== DETALHE =====================

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VeiculoDetalheResponse>> Obter(Guid id)
    {
        var veiculo = await CarregarCompleto(id);
        if (veiculo is null) return NotFound();
        return await Detalhe(veiculo);
    }

    // ===================== CRIAR =====================

    [Permissao(Permissoes.EstoqueEditar)]
    [HttpPost]
    public async Task<ActionResult<VeiculoDetalheResponse>> Criar(VeiculoForm form)
    {
        var veiculo = new Veiculo { Marca = form.Marca, Modelo = form.Modelo };
        VeiculoMapper.Aplicar(form, veiculo, Relogio.Hoje());
        veiculo.EmpresaId ??= await EmpresaPadrao();
        if (!await acesso.PodeAsync(Permissoes.EstoqueCustos))
            veiculo.PrecoCompra = null; // quem não vê custo também não define custo

        if (!await Validar(veiculo, idAtual: null))
            return ValidationProblem(ModelState);

        db.Veiculos.Add(veiculo);
        RegistrarHistorico(veiculo.Id, $"Veículo cadastrado ({VeiculoMapper.Nome(veiculo.Operacao)}).");
        await db.SaveChangesAsync();

        var criado = await CarregarCompleto(veiculo.Id);
        return CreatedAtAction(nameof(Obter), new { id = veiculo.Id }, await Detalhe(criado!));
    }

    // ===================== EDITAR =====================

    [Permissao(Permissoes.EstoqueEditar)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<VeiculoDetalheResponse>> Editar(Guid id, VeiculoForm form)
    {
        var veiculo = await db.Veiculos.FirstOrDefaultAsync(v => v.Id == id);
        if (veiculo is null) return NotFound();

        var antes = VeiculoMapper.Fotografar(veiculo);
        var precoCompraAnterior = veiculo.PrecoCompra;
        var empresaAnterior = veiculo.EmpresaId;
        VeiculoMapper.Aplicar(form, veiculo, Relogio.Hoje());
        veiculo.EmpresaId ??= await EmpresaPadrao();
        if (veiculo.EmpresaId != empresaAnterior && veiculo.Status == StatusVeiculo.Vendido)
        {
            ModelState.AddModelError(nameof(form.EmpresaId), "Carro já vendido: a empresa não pode mais ser trocada.");
            return ValidationProblem(ModelState);
        }
        if (!await acesso.PodeAsync(Permissoes.EstoqueCustos))
            veiculo.PrecoCompra = precoCompraAnterior; // a tela dele não mostra o campo: não pode apagar o valor

        if (!await Validar(veiculo, idAtual: id))
            return ValidationProblem(ModelState);

        var mudancas = VeiculoMapper.Diferencas(antes, VeiculoMapper.Fotografar(veiculo));
        foreach (var mudanca in mudancas)
            RegistrarHistorico(id, mudanca);

        if (veiculo.EmpresaId != empresaAnterior)
        {
            var nomes = await db.Empresas.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Nome);
            RegistrarHistorico(id, $"Empresa: {(empresaAnterior is { } a ? nomes.GetValueOrDefault(a) : "-")} → {nomes.GetValueOrDefault(veiculo.EmpresaId!.Value)}");
            // As contas em aberto do carro (despesas e venda em andamento) vão para a nova empresa
            foreach (var d in await db.VeiculoDespesas.Where(d => d.VeiculoId == id).ToListAsync())
                await financeiro.SincronizarDespesaVeiculoAsync(d, veiculo);
            foreach (var venda in await db.Vendas.Include(v => v.Despesas).Include(v => v.Pagamentos).AsSplitQuery()
                         .Where(v => v.VeiculoId == id && v.Status != Domain.Vendas.StatusVenda.Concluida).ToListAsync())
                await financeiro.SincronizarVendaAsync(venda);
        }

        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    // ===================== EXCLUIR =====================

    /// <summary>Soft delete: some da listagem, mas continua no banco.</summary>
    [Permissao(Permissoes.EstoqueExcluir)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var veiculo = await db.Veiculos.FirstOrDefaultAsync(v => v.Id == id);
        if (veiculo is null) return NotFound();

        if (veiculo.Status == StatusVeiculo.Vendido)
            return Problem("Veículo vendido não pode ser excluído.", statusCode: StatusCodes.Status409Conflict);
        if (await db.Vendas.AnyAsync(v => v.VeiculoId == id && v.Status != StatusVenda.Cancelada))
            return Problem("Este veículo está numa negociação. Cancele a negociação antes de excluir.",
                statusCode: StatusCodes.Status409Conflict);

        RegistrarHistorico(id, "Veículo excluído.");
        db.Veiculos.Remove(veiculo);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== DESPESAS =====================

    [Permissao(Permissoes.EstoqueEditar)]
    [Permissao(Permissoes.EstoqueCustos)]
    [HttpPost("{id:guid}/despesas")]
    public async Task<ActionResult<VeiculoDetalheResponse>> AdicionarDespesa(Guid id, DespesaForm form)
    {
        var veiculo = await db.Veiculos.FirstOrDefaultAsync(v => v.Id == id);
        if (veiculo is null) return NotFound();

        var despesa = new VeiculoDespesa
        {
            VeiculoId = id,
            Data = form.Data ?? Relogio.Hoje(),
            Categoria = form.Categoria,
            Descricao = form.Descricao.Trim(),
            Valor = Math.Round(form.Valor, 2),
            Pagador = form.Pagador
        };
        db.VeiculoDespesas.Add(despesa);

        var pagador = despesa.Pagador == PagadorDespesa.Loja ? "loja" : "proprietário";
        RegistrarHistorico(id,
            $"Despesa adicionada: {VeiculoMapper.Nome(despesa.Categoria)} - {despesa.Descricao} " +
            $"({VeiculoMapper.Dinheiro(despesa.Valor)}, paga pelo {pagador}).");

        await financeiro.SincronizarDespesaVeiculoAsync(despesa, veiculo);
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    [Permissao(Permissoes.EstoqueEditar)]
    [Permissao(Permissoes.EstoqueCustos)]
    [HttpDelete("{id:guid}/despesas/{despesaId:guid}")]
    public async Task<ActionResult<VeiculoDetalheResponse>> RemoverDespesa(Guid id, Guid despesaId)
    {
        var despesa = await db.VeiculoDespesas.FirstOrDefaultAsync(d => d.Id == despesaId && d.VeiculoId == id);
        if (despesa is null) return NotFound();

        db.VeiculoDespesas.Remove(despesa);
        RegistrarHistorico(id,
            $"Despesa removida: {despesa.Descricao} ({VeiculoMapper.Dinheiro(despesa.Valor)}).");

        await financeiro.SincronizarDespesaVeiculoAsync(despesa, await db.Veiculos.FirstAsync(v => v.Id == id));
        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    // ===================== DOCUMENTOS / ARQUIVOS =====================

    /// <summary>Envia um documento do veículo (CRLV, ATPV, laudo, foto...). Formulário multipart.</summary>
    [Permissao(Permissoes.EstoqueEditar)]
    [HttpPost("{id:guid}/arquivos")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 16 * 1024 * 1024)]
    public async Task<ActionResult<VeiculoDetalheResponse>> EnviarArquivo(
        Guid id, IFormFile arquivo, [FromForm] TipoArquivoVeiculo tipo, [FromForm] string? descricao)
    {
        if (!await db.Veiculos.AnyAsync(v => v.Id == id)) return NotFound();

        var resultado = await arquivos.ReceberAsync(arquivo, User);
        if (resultado.Erro is not null)
            return BadRequest(new { mensagem = resultado.Erro });

        db.VeiculoArquivos.Add(new VeiculoArquivo
        {
            VeiculoId = id,
            ArquivoId = resultado.Arquivo!.Id,
            Arquivo = resultado.Arquivo,
            Tipo = tipo,
            Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim()[..Math.Min(descricao.Trim().Length, 150)]
        });
        RegistrarHistorico(id, $"Documento enviado: {VeiculoMapper.Nome(tipo)} ({resultado.Arquivo.NomeOriginal}).");

        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    /// <summary>Abre o documento no navegador (ou baixa, com ?baixar=true).</summary>
    [HttpGet("{id:guid}/arquivos/{vinculoId:guid}")]
    public async Task<IActionResult> AbrirArquivo(Guid id, Guid vinculoId, bool baixar = false)
    {
        var vinculo = await db.VeiculoArquivos
            .Include(a => a.Arquivo)
            .FirstOrDefaultAsync(a => a.Id == vinculoId && a.VeiculoId == id);
        if (vinculo is null) return NotFound();

        var conteudo = await arquivos.AbrirAsync(vinculo.Arquivo);
        if (conteudo is null) return NotFound();

        // O navegador não deve "adivinhar" o tipo: usamos o que detectamos no envio.
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.CacheControl] = "private, no-store";

        if (baixar)
            return File(conteudo, vinculo.Arquivo.TipoConteudo, vinculo.Arquivo.NomeOriginal);

        var disposicao = new ContentDispositionHeaderValue("inline");
        disposicao.SetHttpFileName(vinculo.Arquivo.NomeOriginal);
        Response.Headers[HeaderNames.ContentDisposition] = disposicao.ToString();
        return File(conteudo, vinculo.Arquivo.TipoConteudo);
    }

    [Permissao(Permissoes.EstoqueEditar)]
    [HttpDelete("{id:guid}/arquivos/{vinculoId:guid}")]
    public async Task<ActionResult<VeiculoDetalheResponse>> RemoverArquivo(Guid id, Guid vinculoId)
    {
        var vinculo = await db.VeiculoArquivos
            .Include(a => a.Arquivo)
            .FirstOrDefaultAsync(a => a.Id == vinculoId && a.VeiculoId == id);
        if (vinculo is null) return NotFound();

        // Soft delete: some da tela, mas o arquivo continua guardado (histórico / LGPD).
        db.VeiculoArquivos.Remove(vinculo);
        db.Arquivos.Remove(vinculo.Arquivo);
        RegistrarHistorico(id, $"Documento removido: {VeiculoMapper.Nome(vinculo.Tipo)} ({vinculo.Arquivo.NomeOriginal}).");

        await db.SaveChangesAsync();
        return await Detalhe((await CarregarCompleto(id))!);
    }

    // ===================== AUXILIARES =====================

    private async Task<VeiculoDetalheResponse> Detalhe(Veiculo veiculo) =>
        VeiculoMapper.ParaDetalhe(veiculo, Relogio.Hoje(), await acesso.PodeAsync(Permissoes.EstoqueCustos));

    private Task<Veiculo?> CarregarCompleto(Guid id) =>
        db.Veiculos
            .Include(v => v.Despesas)
            .Include(v => v.Historico)
            .Include(v => v.Arquivos).ThenInclude(a => a.Arquivo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    /// <summary>Empresa de um carro novo: a escolhida no topo, senão a principal.</summary>
    private async Task<Guid?> EmpresaPadrao() =>
        (await acesso.ObterAsync())?.EmpresaParaLancar
        ?? await db.Empresas.Where(e => e.Principal).Select(e => (Guid?)e.Id).FirstOrDefaultAsync();

    private async Task<bool> Validar(Veiculo v, Guid? idAtual)
    {
        if (v.EmpresaId is null || !await db.Empresas.AnyAsync(e => e.Id == v.EmpresaId && e.Ativa))
            ModelState.AddModelError("EmpresaId", "Escolha a empresa (CNPJ) dona do carro.");

        if (v.AnoModelo < v.AnoFabricacao || v.AnoModelo > v.AnoFabricacao + 1)
            ModelState.AddModelError(nameof(v.AnoModelo), "O ano do modelo deve ser igual ao de fabricação ou o ano seguinte.");

        if (v.Placa is not null && !PlacaValida().IsMatch(v.Placa))
            ModelState.AddModelError(nameof(v.Placa), "Placa inválida. Use o formato ABC1234 ou ABC1D23.");

        if (v.Chassi is not null && v.Chassi.Length != 17)
            ModelState.AddModelError(nameof(v.Chassi), "O chassi deve ter 17 caracteres.");

        if (v.Renavam is not null && v.Renavam.Length is < 9 or > 11)
            ModelState.AddModelError(nameof(v.Renavam), "Renavam inválido.");

        if (v.Status == StatusVeiculo.Devolvido && v.Operacao != OperacaoVeiculo.Consignado)
            ModelState.AddModelError(nameof(v.Status), "Somente veículo consignado pode ser devolvido.");

        if (v.Placa is not null &&
            await db.Veiculos.AnyAsync(x => x.Placa == v.Placa && x.Id != idAtual))
            ModelState.AddModelError(nameof(v.Placa), $"Já existe um veículo com a placa {v.Placa} no estoque.");

        return ModelState.IsValid;
    }

    private void RegistrarHistorico(Guid veiculoId, string descricao)
    {
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId);

        db.VeiculoHistoricos.Add(new VeiculoHistorico
        {
            VeiculoId = veiculoId,
            Data = DateTime.UtcNow,
            Descricao = descricao,
            UsuarioId = usuarioId == Guid.Empty ? null : usuarioId,
            UsuarioNome = User.FindFirst(ClaimTypes.Name)?.Value
        });
    }
}
