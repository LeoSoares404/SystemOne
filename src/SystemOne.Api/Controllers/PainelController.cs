using Microsoft.AspNetCore.Authorization;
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
/// Painel: o resumo da loja na primeira tela. Cada bloco só vem se o perfil puder ver aquele assunto.
/// </summary>
[ApiController]
[Route("api/painel")]
[Authorize]
public class PainelController(SystemOneDbContext db, AcessoAtual acesso) : ControllerBase
{
    public record CarroParado(Guid Id, string Nome, string? Placa, int Dias, decimal? Preco);
    public record EstoquePainel(int Disponiveis, int EmNegociacao, decimal ValorAnunciado, decimal? Custo, int MediaDias,
        int ParadosMais60, IReadOnlyList<CarroParado> MaisAntigos);

    public record Periodo(int Quantidade, decimal Faturamento, decimal? Lucro);
    public record MesVendas(string Mes, int Quantidade, decimal Faturamento);
    public record Ranking(string Nome, int Quantidade, decimal Valor);
    public record Entrega(Guid Id, int Numero, string Cliente, string Veiculo, DateOnly? Data, decimal Falta);
    public record VendasPainel(Periodo Mes, Periodo MesAnterior, int Abertas, IReadOnlyList<MesVendas> UltimosMeses,
        IReadOnlyList<Ranking> PorVendedor, IReadOnlyList<Ranking> PorOrigem, IReadOnlyList<Entrega> ProximasEntregas);

    public record FinanceiroPainel(decimal Saldo, decimal ReceberHoje, decimal PagarHoje, decimal ReceberVencido,
        decimal PagarVencido, decimal Receber7Dias, decimal Pagar7Dias);

    public record PainelResponse(DateOnly Hoje, EstoquePainel? Estoque, VendasPainel? Vendas, FinanceiroPainel? Financeiro);

    [HttpGet]
    public async Task<ActionResult<PainelResponse>> Obter()
    {
        var a = await acesso.ObterAsync();
        if (a?.LojaId is null) return Forbid();

        var hoje = Relogio.Hoje();
        var custos = await acesso.PodeAsync(Permissoes.EstoqueCustos);

        // Estoque: da loja toda. Vendas e financeiro: das empresas escolhidas no topo.
        var empresas = a.EmpresasVisiveis.ToArray();
        return new PainelResponse(hoje,
            await acesso.PodeAsync(Permissoes.EstoqueVer) ? await Estoque(hoje, custos) : null,
            await acesso.PodeAsync(Permissoes.VendasVer) ? await Vendas(hoje, custos, empresas) : null,
            await acesso.PodeAsync(Permissoes.FinanceiroVer) ? await Financeiro(hoje, empresas) : null);
    }

    // ===================== ESTOQUE =====================

    private async Task<EstoquePainel> Estoque(DateOnly hoje, bool custos)
    {
        var carros = await db.Veiculos.AsNoTracking().Include(v => v.Despesas)
            .Where(v => v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado)
            .ToListAsync();
        var disponiveis = carros.Where(v => v.Status == StatusVeiculo.Disponivel).ToList();

        return new EstoquePainel(
            disponiveis.Count,
            carros.Count - disponiveis.Count,
            disponiveis.Sum(v => v.PrecoVenda ?? 0),
            custos ? disponiveis.Where(v => v.Operacao == OperacaoVeiculo.Proprio).Sum(v => v.CustoTotal) : null,
            disponiveis.Count == 0 ? 0 : (int)Math.Round(disponiveis.Average(v => v.DiasEmEstoque(hoje))),
            disponiveis.Count(v => v.DiasEmEstoque(hoje) > 60),
            disponiveis.OrderByDescending(v => v.DiasEmEstoque(hoje)).Take(10)
                .Select(v => new CarroParado(v.Id, $"{v.Marca} {v.Modelo} {v.AnoFormatado}", v.Placa, v.DiasEmEstoque(hoje), v.PrecoVenda))
                .ToList());
    }

    // ===================== VENDAS =====================

    private async Task<VendasPainel> Vendas(DateOnly hoje, bool custos, Guid[] empresas)
    {
        var inicioMes = new DateOnly(hoje.Year, hoje.Month, 1);
        var inicio6 = inicioMes.AddMonths(-5);
        var inicioAnterior = inicioMes.AddMonths(-1);

        // Concluídas dos últimos 6 meses (o mês anterior está dentro)
        var concluidas = await db.Vendas.AsNoTracking()
            .Include(v => v.Despesas).Include(v => v.Pagamentos).AsSplitQuery()
            .Where(v => v.Status == StatusVenda.Concluida && v.DataConclusao >= inicio6)
            .Where(v => v.EmpresaId != null && empresas.Contains(v.EmpresaId.Value))
            .ToListAsync();

        var veiculoIds = concluidas.Select(v => v.VeiculoId).Distinct().ToList();
        var carros = custos
            ? await db.Veiculos.AsNoTracking().IgnoreQueryFilters().Include(v => v.Despesas)
                .Where(v => veiculoIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id)
            : new Dictionary<Guid, Veiculo>();

        Periodo Resumo(IEnumerable<Venda> vs)
        {
            var lista = vs.ToList();
            decimal? lucro = null;
            if (custos)
            {
                var lucros = lista.Select(v => VendasController.LucroDa(v, carros[v.VeiculoId])).ToList();
                // Sem preço de compra em algum carro, o lucro do período fica incompleto: não mostra
                lucro = lucros.Any(l => l is null) ? null : lucros.Sum(l => l!.Value);
            }
            return new Periodo(lista.Count, lista.Sum(v => v.ValorVenda), lucro);
        }

        var doMes = concluidas.Where(v => v.DataConclusao >= inicioMes).ToList();
        var doAnterior = concluidas.Where(v => v.DataConclusao >= inicioAnterior && v.DataConclusao < inicioMes);

        var meses = Enumerable.Range(0, 6).Select(i => inicio6.AddMonths(i)).Select(m =>
        {
            var vs = concluidas.Where(v => v.DataConclusao >= m && v.DataConclusao < m.AddMonths(1)).ToList();
            return new MesVendas($"{m.Year}-{m.Month:00}", vs.Count, vs.Sum(v => v.ValorVenda));
        }).ToList();

        var vendedorIds = doMes.Where(v => v.VendedorId != null).Select(v => v.VendedorId!.Value).Distinct().ToList();
        var nomes = await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
            .Where(f => vendedorIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, f => f.Nome);
        var porVendedor = doMes
            .GroupBy(v => v.VendedorId is { } id ? nomes.GetValueOrDefault(id, "Vendedor") : "Sem vendedor")
            .Select(g => new Ranking(g.Key, g.Count(), g.Sum(v => v.ValorVenda)))
            .OrderByDescending(r => r.Quantidade).ThenByDescending(r => r.Valor).ToList();
        var porOrigem = doMes
            .GroupBy(v => v.Origem ?? "Não informada")
            .Select(g => new Ranking(g.Key, g.Count(), g.Sum(v => v.ValorVenda)))
            .OrderByDescending(r => r.Quantidade).ToList();

        // Negociações abertas e as próximas entregas (reservadas)
        var abertas = await db.Vendas.AsNoTracking()
            .Include(v => v.Despesas).Include(v => v.Pagamentos).Include(v => v.Trocas).AsSplitQuery()
            .Where(v => v.Status == StatusVenda.EmNegociacao || v.Status == StatusVenda.Reservada)
            .Where(v => v.EmpresaId != null && empresas.Contains(v.EmpresaId.Value))
            .ToListAsync();
        var reservadas = abertas.Where(v => v.Status == StatusVenda.Reservada)
            .OrderBy(v => v.DataEntregaPrevista ?? DateOnly.MaxValue).Take(5).ToList();
        var clienteIds = reservadas.Select(v => v.ClienteId).ToList();
        var carroIds = reservadas.Select(v => v.VeiculoId).ToList();
        var clientes = await db.Clientes.AsNoTracking().IgnoreQueryFilters()
            .Where(c => clienteIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome);
        var carrosReservados = await db.Veiculos.AsNoTracking().IgnoreQueryFilters()
            .Where(v => carroIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => $"{v.Marca} {v.Modelo}");

        return new VendasPainel(
            Resumo(doMes), Resumo(doAnterior), abertas.Count, meses, porVendedor, porOrigem,
            reservadas.Select(v => new Entrega(v.Id, v.Numero, clientes.GetValueOrDefault(v.ClienteId, "—"),
                carrosReservados.GetValueOrDefault(v.VeiculoId, "—"), v.DataEntregaPrevista, v.Falta)).ToList());
    }

    // ===================== FINANCEIRO =====================

    private async Task<FinanceiroPainel> Financeiro(DateOnly hoje, Guid[] empresas)
    {
        var semana = hoje.AddDays(7);
        var daEmpresa = db.Lancamentos.AsNoTracking().Where(l => l.EmpresaId != null && empresas.Contains(l.EmpresaId.Value));
        var abertas = daEmpresa.Where(l => !l.Pago);
        async Task<decimal> Soma(IQueryable<Lancamento> q) => await q.SumAsync(l => (decimal?)l.Valor) ?? 0;

        var contas = await db.ContasFinanceiras.AsNoTracking()
            .Where(c => c.Ativa && c.EmpresaId != null && empresas.Contains(c.EmpresaId.Value)).ToListAsync();
        var contaIds = contas.Select(c => c.Id).ToList();
        var movimento = await daEmpresa
            .Where(l => l.Pago && l.ContaFinanceiraId != null && contaIds.Contains(l.ContaFinanceiraId.Value))
            .SumAsync(l => (decimal?)(l.Tipo == TipoLancamento.Receber ? (l.ValorPago ?? l.Valor) : -(l.ValorPago ?? l.Valor))) ?? 0;

        return new FinanceiroPainel(
            contas.Sum(c => c.SaldoInicial) + movimento,
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento == hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento == hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento < hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento < hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento > hoje && l.Vencimento <= semana)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento > hoje && l.Vencimento <= semana)));
    }
}
