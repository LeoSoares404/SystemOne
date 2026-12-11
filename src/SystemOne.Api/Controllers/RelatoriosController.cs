using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Domain.Financeiro;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Relatórios: vendas, comissões, estoque e custos, fluxo de caixa.
/// - Vendas, comissões e fluxo: das empresas escolhidas no topo (como o financeiro).
/// - Estoque: da loja toda (estoque é compartilhado), com a empresa de cada carro.
/// - Custo e lucro só para quem tem "ver custo e lucro"; comissões só para quem tem "ver salário e comissão".
/// A tela mostra, imprime (PDF) e baixa em Excel a partir destes dados.
/// </summary>
[ApiController]
[Route("api/relatorios")]
[Permissao(Permissoes.RelatoriosVer)]
public class RelatoriosController(SystemOneDbContext db, AcessoAtual acesso) : ControllerBase
{
    private async Task<Guid[]> Empresas() => (await acesso.ObterAsync())!.EmpresasVisiveis.ToArray();

    private async Task<Dictionary<Guid, string>> NomesEmpresas() =>
        await db.Empresas.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Nome);

    /// <summary>Período padrão: o mês atual.</summary>
    private static (DateOnly De, DateOnly Ate) Periodo(DateOnly? de, DateOnly? ate)
    {
        var hoje = Relogio.Hoje();
        var inicio = de ?? new DateOnly(hoje.Year, hoje.Month, 1);
        var fim = ate ?? inicio.AddMonths(1).AddDays(-1);
        return fim < inicio ? (fim, inicio) : (inicio, fim);
    }

    private ObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    // ===================== VENDAS =====================

    public record LinhaVenda(Guid Id, int Numero, DateOnly Data, string Veiculo, string? Placa, string Cliente,
        string? Vendedor, string? Origem, decimal ValorVenda, decimal Recebido, decimal Falta, decimal? Lucro, string? Empresa);

    public record RelatorioVendas(DateOnly De, DateOnly Ate, bool ComLucro, List<LinhaVenda> Linhas,
        int Quantidade, decimal Total, decimal? LucroTotal, decimal TicketMedio);

    /// <summary>Vendas concluídas no período (pela data de conclusão).</summary>
    [HttpGet("vendas")]
    public async Task<ActionResult<RelatorioVendas>> Vendas(DateOnly? de, DateOnly? ate)
    {
        var (inicio, fim) = Periodo(de, ate);
        if (fim.DayNumber - inicio.DayNumber > 800) return Erro("Escolha um período de até 2 anos.");
        var empresas = await Empresas();
        var custos = await acesso.PodeAsync(Permissoes.EstoqueCustos);

        var vendas = await db.Vendas.AsNoTracking()
            .Include(v => v.Despesas).Include(v => v.Pagamentos).Include(v => v.Trocas).AsSplitQuery()
            .Where(v => v.Status == StatusVenda.Concluida && v.DataConclusao >= inicio && v.DataConclusao <= fim)
            .Where(v => v.EmpresaId != null && empresas.Contains(v.EmpresaId.Value))
            .OrderBy(v => v.DataConclusao).ThenBy(v => v.Numero)
            .ToListAsync();

        var carroIds = vendas.Select(v => v.VeiculoId).Distinct().ToList();
        var clienteIds = vendas.Select(v => v.ClienteId).Distinct().ToList();
        var vendedorIds = vendas.Where(v => v.VendedorId != null).Select(v => v.VendedorId!.Value).Distinct().ToList();
        var carros = await db.Veiculos.AsNoTracking().IgnoreQueryFilters().Include(c => c.Despesas)
            .Where(c => carroIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        var clientes = await db.Clientes.AsNoTracking().IgnoreQueryFilters()
            .Where(c => clienteIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome);
        var vendedores = await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
            .Where(f => vendedorIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, f => f.Nome);
        var nomes = await NomesEmpresas();

        var linhas = vendas.Select(v =>
        {
            var c = carros[v.VeiculoId];
            return new LinhaVenda(v.Id, v.Numero, v.DataConclusao!.Value, $"{c.Marca} {c.Modelo} {c.AnoFormatado}", c.Placa,
                clientes.GetValueOrDefault(v.ClienteId, "—"),
                v.VendedorId is { } vid ? vendedores.GetValueOrDefault(vid) : null, v.Origem,
                v.ValorVenda, v.TotalRecebido, v.Falta,
                custos ? VendasController.LucroDa(v, c) : null,
                v.EmpresaId is { } e ? nomes.GetValueOrDefault(e) : null);
        }).ToList();

        var total = linhas.Sum(l => l.ValorVenda);
        return new RelatorioVendas(inicio, fim, custos, linhas, linhas.Count, total,
            custos ? linhas.Sum(l => l.Lucro ?? 0) : null,
            linhas.Count == 0 ? 0 : Math.Round(total / linhas.Count, 2));
    }

    // ===================== COMISSÕES =====================

    public record LinhaComissao(Guid VendaId, int Numero, DateOnly Data, string Veiculo, string? Placa,
        decimal ValorVenda, decimal Comissao, bool Paga, DateOnly? PagaEm);

    public record ComissaoVendedor(string Vendedor, int Vendas, decimal TotalVendido, decimal Comissao,
        decimal Paga, decimal APagar, List<LinhaComissao> Linhas);

    public record RelatorioComissoes(DateOnly De, DateOnly Ate, List<ComissaoVendedor> Vendedores,
        decimal Total, decimal TotalPago, decimal TotalAPagar);

    /// <summary>Comissões das vendas concluídas no período, por vendedor (com o que já foi pago).</summary>
    [HttpGet("comissoes")]
    public async Task<ActionResult<RelatorioComissoes>> Comissoes(DateOnly? de, DateOnly? ate)
    {
        if (!await acesso.PodeAsync(Permissoes.FuncionariosSalarios))
            return StatusCode(403, new { mensagem = "Para ver comissões, o seu perfil precisa de \"Ver salário e comissão\"." });

        var (inicio, fim) = Periodo(de, ate);
        if (fim.DayNumber - inicio.DayNumber > 800) return Erro("Escolha um período de até 2 anos.");
        var empresas = await Empresas();

        var vendas = await db.Vendas.AsNoTracking()
            .Where(v => v.Status == StatusVenda.Concluida && v.DataConclusao >= inicio && v.DataConclusao <= fim)
            .Where(v => v.EmpresaId != null && empresas.Contains(v.EmpresaId.Value))
            .Where(v => v.VendedorId != null && v.ComissaoValor > 0)
            .OrderBy(v => v.DataConclusao).ThenBy(v => v.Numero)
            .ToListAsync();

        var ids = vendas.Select(v => v.Id).ToList();
        var pagamentos = await db.Lancamentos.AsNoTracking()
            .Where(l => l.Origem == OrigemLancamento.VendaComissao && l.OrigemId != null && ids.Contains(l.OrigemId.Value))
            .Select(l => new { VendaId = l.OrigemId!.Value, l.Pago, l.DataPagamento })
            .ToListAsync();
        var pago = pagamentos.GroupBy(p => p.VendaId).ToDictionary(g => g.Key, g => g.First());

        var carroIds = vendas.Select(v => v.VeiculoId).Distinct().ToList();
        var carros = await db.Veiculos.AsNoTracking().IgnoreQueryFilters()
            .Where(c => carroIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        var vendedorIds = vendas.Select(v => v.VendedorId!.Value).Distinct().ToList();
        var vendedores = await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
            .Where(f => vendedorIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, f => f.Nome);

        var grupos = vendas.GroupBy(v => v.VendedorId!.Value).Select(g =>
        {
            var linhas = g.Select(v =>
            {
                var c = carros[v.VeiculoId];
                var p = pago.GetValueOrDefault(v.Id);
                return new LinhaComissao(v.Id, v.Numero, v.DataConclusao!.Value, $"{c.Marca} {c.Modelo}", c.Placa,
                    v.ValorVenda, v.ComissaoValor, p?.Pago == true, p?.DataPagamento);
            }).ToList();
            var total = linhas.Sum(l => l.Comissao);
            var jaPago = linhas.Where(l => l.Paga).Sum(l => l.Comissao);
            return new ComissaoVendedor(vendedores.GetValueOrDefault(g.Key, "—"), linhas.Count, linhas.Sum(l => l.ValorVenda),
                total, jaPago, total - jaPago, linhas);
        }).OrderByDescending(x => x.Comissao).ToList();

        return new RelatorioComissoes(inicio, fim, grupos,
            grupos.Sum(x => x.Comissao), grupos.Sum(x => x.Paga), grupos.Sum(x => x.APagar));
    }

    // ===================== ESTOQUE E CUSTOS =====================

    public record LinhaEstoque(Guid Id, string? Placa, string Marca, string Modelo, string Ano, string? Cor, int? Km,
        OperacaoVeiculo Operacao, StatusVeiculo Status, string? Empresa, DateOnly Entrada, int Dias,
        decimal? PrecoCompra, decimal DespesasLoja, decimal? Custo, decimal? PrecoVenda, decimal? Fipe, decimal? LucroPrevisto);

    public record RelatorioEstoque(DateOnly Data, bool ComCustos, List<LinhaEstoque> Linhas, int Quantidade,
        decimal TotalAnunciado, decimal? TotalCusto, decimal? LucroPrevistoTotal, int Parados60, double DiasMedio);

    /// <summary>Carros no pátio hoje (disponíveis e reservados), de todas as empresas da loja.</summary>
    [HttpGet("estoque")]
    public async Task<RelatorioEstoque> Estoque()
    {
        var hoje = Relogio.Hoje();
        var custos = await acesso.PodeAsync(Permissoes.EstoqueCustos);
        var carros = await db.Veiculos.AsNoTracking().Include(v => v.Despesas)
            .Where(v => v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado)
            .OrderBy(v => v.DataEntrada).ThenBy(v => v.Modelo)
            .ToListAsync();
        var nomes = await NomesEmpresas();

        var linhas = carros.Select(v => new LinhaEstoque(v.Id, v.Placa, v.Marca, v.Modelo, v.AnoFormatado, v.Cor, v.Km,
            v.Operacao, v.Status, v.EmpresaId is { } e ? nomes.GetValueOrDefault(e) : null, v.DataEntrada, v.DiasEmEstoque(hoje),
            custos ? v.PrecoCompra : null, custos ? v.TotalDespesasLoja : 0, custos ? v.CustoTotal : null,
            v.PrecoVenda, v.ValorFipe, custos ? v.LucroPrevisto : null)).ToList();

        return new RelatorioEstoque(hoje, custos, linhas, linhas.Count,
            linhas.Sum(l => l.PrecoVenda ?? 0),
            custos ? linhas.Sum(l => l.Custo ?? 0) : null,
            custos ? linhas.Sum(l => l.LucroPrevisto ?? 0) : null,
            linhas.Count(l => l.Dias > 60),
            linhas.Count == 0 ? 0 : Math.Round(linhas.Average(l => l.Dias), 1));
    }

    // ===================== FLUXO DE CAIXA / RESULTADO =====================

    public record LinhaFluxo(string Grupo, CategoriaLancamento Categoria, List<decimal> Meses, decimal Total);

    public record RelatorioFluxo(DateOnly De, DateOnly Ate, List<string> Meses,
        List<LinhaFluxo> Entradas, List<LinhaFluxo> Saidas,
        List<decimal> TotalEntradas, List<decimal> TotalSaidas, List<decimal> Resultado, List<decimal> Acumulado,
        decimal SomaEntradas, decimal SomaSaidas, decimal SomaResultado);

    /// <summary>
    /// O que de fato entrou e saiu (contas pagas/recebidas, pela data do pagamento), por mês e categoria.
    /// É regime de caixa: mostra o dinheiro, não a venda. Para o contador, vale o resultado contábil dele.
    /// </summary>
    [HttpGet("fluxo")]
    public async Task<ActionResult<RelatorioFluxo>> Fluxo(DateOnly? de, DateOnly? ate)
    {
        var hoje = Relogio.Hoje();
        var inicio = new DateOnly((de ?? hoje.AddMonths(-5)).Year, (de ?? hoje.AddMonths(-5)).Month, 1);
        var fimBase = ate ?? hoje;
        var fim = new DateOnly(fimBase.Year, fimBase.Month, 1).AddMonths(1).AddDays(-1);
        if (fim < inicio) return Erro("A data final é antes da inicial.");
        var meses = new List<DateOnly>();
        for (var m = inicio; m <= fim; m = m.AddMonths(1)) meses.Add(m);
        if (meses.Count > 24) return Erro("Escolha um período de até 24 meses.");

        var empresas = await Empresas();
        var pagos = await db.Lancamentos.AsNoTracking()
            .Where(l => l.Pago && l.DataPagamento >= inicio && l.DataPagamento <= fim)
            .Where(l => l.EmpresaId != null && empresas.Contains(l.EmpresaId.Value))
            .Select(l => new { l.Tipo, l.Categoria, Data = l.DataPagamento!.Value, Valor = l.ValorPago ?? l.Valor })
            .ToListAsync();

        int Indice(DateOnly d) => (d.Year - inicio.Year) * 12 + d.Month - inicio.Month;

        List<LinhaFluxo> Linhas(TipoLancamento tipo) => pagos.Where(l => l.Tipo == tipo)
            .GroupBy(l => l.Categoria)
            .Select(g =>
            {
                var valores = new decimal[meses.Count];
                foreach (var l in g) valores[Indice(l.Data)] += l.Valor;
                return new LinhaFluxo(Grupo(g.Key), g.Key, valores.ToList(), valores.Sum());
            })
            .OrderBy(l => l.Grupo).ThenByDescending(l => l.Total).ToList();

        var entradas = Linhas(TipoLancamento.Receber);
        var saidas = Linhas(TipoLancamento.Pagar);
        List<decimal> Soma(List<LinhaFluxo> ls) => Enumerable.Range(0, meses.Count).Select(i => ls.Sum(l => l.Meses[i])).ToList();
        var totE = Soma(entradas);
        var totS = Soma(saidas);
        var resultado = totE.Zip(totS, (e, s) => e - s).ToList();
        var acumulado = new List<decimal>();
        var corrente = 0m;
        foreach (var r in resultado) { corrente += r; acumulado.Add(corrente); }

        return new RelatorioFluxo(inicio, fim, meses.Select(m => $"{m.Year}-{m.Month:00}").ToList(),
            entradas, saidas, totE, totS, resultado, acumulado, totE.Sum(), totS.Sum(), resultado.Sum());
    }

    /// <summary>Agrupa as categorias como num resultado simples.</summary>
    private static string Grupo(CategoriaLancamento c) => c switch
    {
        CategoriaLancamento.VendaVeiculo or CategoriaLancamento.Financiamento => "Vendas de veículos",
        CategoriaLancamento.RetornoFinanceira or CategoriaLancamento.OutrasReceitas => "Outras receitas",
        CategoriaLancamento.CompraVeiculo or CategoriaLancamento.RepasseConsignado => "Compra e repasse de veículos",
        CategoriaLancamento.Comissao or CategoriaLancamento.DespesaVeiculo or CategoriaLancamento.DespesaVenda => "Custos dos carros e das vendas",
        _ => "Despesas da loja"
    };
}
