using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Comum;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Financeiro;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Financeiro;

/// <summary>
/// Mantém as contas automáticas iguais à origem (venda, despesa do carro).
/// Chame antes do SaveChanges, na mesma requisição: tudo é gravado junto.
///
/// Regras:
/// - Venda reservada ou concluída: cada pagamento e cada retorno viram "a receber"; cada despesa da venda vira "a pagar".
/// - Venda concluída: comissão e, se o carro for consignado, o repasse ao dono viram "a pagar".
/// - O que deixou de existir na origem é apagado, MENOS o que já foi pago (fica como histórico).
/// - O "pago" do pagamento da venda e o da conta andam juntos.
/// </summary>
public class SincronizadorFinanceiro(SystemOneDbContext db)
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private static string Dinheiro(decimal v) => v.ToString("C", PtBr);

    /// <summary>O item continua valendo? (removido nesta requisição ainda não está marcado como excluído)</summary>
    private bool Ativo(EntidadeDaLoja e) => !e.Excluido && db.Entry(e).State != EntityState.Deleted;

    private record Desejado(OrigemLancamento Origem, Guid OrigemId, TipoLancamento Tipo, CategoriaLancamento Categoria,
        string Descricao, string? Favorecido, decimal Valor, DateOnly Vencimento, bool? Pago, DateOnly? DataPagamento,
        FormaPagamento? Forma);

    // ===================== VENDA =====================

    public async Task SincronizarVendaAsync(Venda venda)
    {
        var desejados = new List<Desejado>();

        // A venda é da empresa (CNPJ) do carro. Concluída: fica onde foi vendida.
        if (venda.Status != StatusVenda.Concluida || venda.EmpresaId is null)
            venda.EmpresaId = await db.Veiculos.IgnoreQueryFilters()
                .Where(c => c.Id == venda.VeiculoId).Select(c => c.EmpresaId).FirstOrDefaultAsync() ?? venda.EmpresaId;

        if (venda.Status is StatusVenda.Reservada or StatusVenda.Concluida)
        {
            var cliente = await db.Clientes.AsNoTracking().IgnoreQueryFilters()
                .Where(c => c.Id == venda.ClienteId).Select(c => c.Nome).FirstAsync();
            var veiculo = await db.Veiculos.IgnoreQueryFilters().Include(v => v.Despesas)
                .FirstAsync(v => v.Id == venda.VeiculoId);
            // A placa não vai no texto: a tela mostra a placa do cadastro do veículo (sempre atual) ao lado
            var carro = $"{veiculo.Marca} {veiculo.Modelo}";
            var numero = $"Venda nº {venda.Numero}";

            var pagamentos = venda.Pagamentos.Where(Ativo).ToList();
            foreach (var p in pagamentos)
            {
                var financiamento = p.Forma == FormaPagamento.Financiamento;
                var forma = NomeForma(p.Forma);
                desejados.Add(new Desejado(OrigemLancamento.VendaPagamento, p.Id, TipoLancamento.Receber,
                    financiamento ? CategoriaLancamento.Financiamento : CategoriaLancamento.VendaVeiculo,
                    $"{numero} · {(p.Sinal ? "Sinal · " : "")}{forma}{(p.Observacao is null ? "" : $" · {p.Observacao}")} · {carro}",
                    financiamento ? p.Financeira : cliente,
                    p.Valor, p.Vencimento, p.Pago, p.DataPagamento, p.Forma));

                if (financiamento && p.RetornoValor is > 0)
                    desejados.Add(new Desejado(OrigemLancamento.VendaRetorno, p.Id, TipoLancamento.Receber,
                        CategoriaLancamento.RetornoFinanceira,
                        $"{numero} · Retorno {p.RetornoPercentual:0.##}% sobre {Dinheiro(p.Valor)} (bruto) · {carro}",
                        p.Financeira, p.RetornoValor.Value, p.Vencimento, null, null, null));
            }

            var dataBase = venda.DataReserva ?? venda.DataConclusao ?? venda.DataNegociacao;
            foreach (var d in venda.Despesas.Where(Ativo))
                desejados.Add(new Desejado(OrigemLancamento.VendaDespesa, d.Id, TipoLancamento.Pagar, CategoriaLancamento.DespesaVenda,
                    $"{numero} · {NomeDespesa(d.Tipo)}{(d.Descricao is null ? "" : $" · {d.Descricao}")}" +
                    $"{(d.Pagador == PagadorDespesaVenda.Cliente ? " (cobrada do cliente)" : "")} · {carro}",
                    null, d.Valor, venda.DataEntregaPrevista ?? dataBase, null, null, null));

            if (venda.Status == StatusVenda.Concluida)
            {
                var concluida = venda.DataConclusao ?? Relogio.Hoje();

                if (venda.ComissaoValor > 0 && venda.VendedorId is { } vendedorId)
                {
                    var vendedor = await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
                        .Where(f => f.Id == vendedorId).Select(f => f.Nome).FirstOrDefaultAsync();
                    desejados.Add(new Desejado(OrigemLancamento.VendaComissao, venda.Id, TipoLancamento.Pagar, CategoriaLancamento.Comissao,
                        $"{numero} · Comissão · {carro}", vendedor, venda.ComissaoValor, concluida, null, null, null));
                }

                if (veiculo.Operacao == OperacaoVeiculo.Consignado)
                {
                    var repasse = Saldos.RepasseConsignado(venda.ValorVenda, veiculo.ComissaoLojaPercentual, veiculo.TotalDespesasProprietario);
                    // Combinado: o dono recebe depois que a loja receber tudo do comprador
                    var ultimoRecebimento = pagamentos.Count == 0 ? concluida : pagamentos.Max(p => p.Vencimento);
                    if (repasse > 0)
                        desejados.Add(new Desejado(OrigemLancamento.VendaRepasseConsignado, venda.Id, TipoLancamento.Pagar,
                            CategoriaLancamento.RepasseConsignado,
                            $"{numero} · Repasse do consignado ({veiculo.ComissaoLojaPercentual ?? 0:0.##}% da loja) · {carro}",
                            veiculo.ProprietarioAnteriorNome, repasse,
                            ultimoRecebimento > concluida ? ultimoRecebimento : concluida, null, null, null));
                }
            }
        }

        var existentes = await db.Lancamentos.Where(l => l.VendaId == venda.Id && l.Origem != OrigemLancamento.Manual).ToListAsync();
        await Aplicar(desejados, existentes, venda.EmpresaId, l => { l.VendaId = venda.Id; l.VeiculoId = venda.VeiculoId; });
    }

    // ===================== DESPESA DO VEÍCULO =====================

    /// <summary>Despesa que a loja paga vira conta a pagar. A do proprietário não (sai do repasse).</summary>
    public async Task SincronizarDespesaVeiculoAsync(VeiculoDespesa despesa, Veiculo veiculo)
    {
        var desejados = new List<Desejado>();
        if (Ativo(despesa) && despesa.Pagador == PagadorDespesa.Loja)
            desejados.Add(new Desejado(OrigemLancamento.VeiculoDespesa, despesa.Id, TipoLancamento.Pagar, CategoriaLancamento.DespesaVeiculo,
                $"{despesa.Descricao} · {veiculo.Marca} {veiculo.Modelo}",
                null, despesa.Valor, despesa.Data, null, null, null));

        var existentes = await db.Lancamentos
            .Where(l => l.Origem == OrigemLancamento.VeiculoDespesa && l.OrigemId == despesa.Id).ToListAsync();
        await Aplicar(desejados, existentes, veiculo.EmpresaId, l => l.VeiculoId = veiculo.Id);
    }

    // ===================== RECALCULAR TUDO =====================

    /// <summary>Refaz as contas automáticas de todas as vendas e despesas (para quem já tinha dados antes do Financeiro).</summary>
    public async Task<int> RecalcularTudoAsync()
    {
        var vendas = await db.Vendas.Include(v => v.Despesas).Include(v => v.Pagamentos).AsSplitQuery().ToListAsync();
        foreach (var v in vendas) await SincronizarVendaAsync(v);

        var despesas = await db.VeiculoDespesas.ToListAsync();
        var ids = despesas.Select(d => d.VeiculoId).Distinct().ToList();
        var veiculos = await db.Veiculos.IgnoreQueryFilters()
            .Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id);
        foreach (var d in despesas) await SincronizarDespesaVeiculoAsync(d, veiculos[d.VeiculoId]);

        return vendas.Count + despesas.Count;
    }

    // ===================== AUXILIARES =====================

    /// <param name="empresaId">Empresa (CNPJ) do carro: as contas vão para o financeiro dela.</param>
    private async Task Aplicar(List<Desejado> desejados, List<Lancamento> existentes, Guid? empresaId, Action<Lancamento> ligar)
    {
        Guid? contaPadrao = null;
        async Task<Guid?> ContaPadrao() => contaPadrao ??= await db.ContasFinanceiras
            .Where(c => c.Padrao && c.Ativa && c.EmpresaId == empresaId).Select(c => (Guid?)c.Id).FirstOrDefaultAsync();

        foreach (var d in desejados)
        {
            var l = existentes.FirstOrDefault(x => x.Origem == d.Origem && x.OrigemId == d.OrigemId);
            if (l is null)
            {
                l = new Lancamento { Descricao = d.Descricao, Origem = d.Origem, OrigemId = d.OrigemId };
                ligar(l);
                db.Lancamentos.Add(l);
            }
            // Carro mudou de empresa: a conta em aberto vai junto; a já paga fica onde o dinheiro saiu/entrou
            if (!l.Pago && empresaId is not null) l.EmpresaId = empresaId;
            l.EmpresaId ??= empresaId;
            l.Tipo = d.Tipo;
            l.Categoria = d.Categoria;
            l.Descricao = d.Descricao.Length > 250 ? d.Descricao[..250] : d.Descricao;
            l.Favorecido = d.Favorecido is { Length: > 150 } f ? f[..150] : d.Favorecido;
            l.Valor = d.Valor;
            l.Vencimento = d.Vencimento;
            if (d.Forma is not null) l.Forma = d.Forma;

            // Pagamento da venda: o "recebido" de lá manda aqui
            if (d.Pago is { } pago)
            {
                if (pago && !l.Pago) l.Baixar(d.DataPagamento ?? Relogio.Hoje(), null, await ContaPadrao(), d.Forma);
                else if (pago && l.Pago) l.DataPagamento = d.DataPagamento ?? l.DataPagamento;
                else if (!pago && l.Pago) l.Estornar();
            }
        }

        // O que sumiu da origem: apaga, menos o que já foi pago
        foreach (var l in existentes.Where(x => !desejados.Any(d => d.Origem == x.Origem && d.OrigemId == x.OrigemId)))
        {
            if (l.Pago) l.Observacao = "A origem desta conta foi removida ou cancelada; mantida porque já foi paga.";
            else db.Lancamentos.Remove(l);
        }
    }

    private static string NomeForma(FormaPagamento f) => f switch
    {
        FormaPagamento.Pix => "PIX",
        FormaPagamento.Transferencia => "Transferência",
        FormaPagamento.CartaoDebito => "Cartão de débito",
        FormaPagamento.CartaoCredito => "Cartão de crédito",
        FormaPagamento.Deposito => "Depósito",
        FormaPagamento.NotaPromissoria => "Nota promissória",
        _ => f.ToString()
    };

    private static string NomeDespesa(TipoDespesaVenda t) => t switch
    {
        TipoDespesaVenda.Transferencia => "Transferência",
        TipoDespesaVenda.Ipva => "IPVA",
        _ => t.ToString()
    };
}
