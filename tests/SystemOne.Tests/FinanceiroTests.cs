using SystemOne.Domain.Financeiro;

namespace SystemOne.Tests;

public class FinanceiroTests
{
    [Fact]
    public void Parcelar_joga_os_centavos_na_ultima()
    {
        Assert.Equal(new[] { 33.33m, 33.33m, 33.34m }, Saldos.Parcelar(100m, 3).ToArray());
        Assert.Equal(100m, Saldos.Parcelar(100m, 3).Sum());
    }

    [Fact]
    public void Saldo_soma_recebidos_e_tira_pagos_so_da_conta()
    {
        var caixa = new ContaFinanceira { Nome = "Caixa", SaldoInicial = 1_000m };
        var outra = new ContaFinanceira { Nome = "Banco" };
        var lancamentos = new List<Lancamento>
        {
            new() { Descricao = "Sinal", Tipo = TipoLancamento.Receber, Valor = 5_000m, Pago = true, ContaFinanceiraId = caixa.Id },
            new() { Descricao = "Comissão", Tipo = TipoLancamento.Pagar, Valor = 250m, Pago = true, ContaFinanceiraId = caixa.Id },
            new() { Descricao = "Aberta", Tipo = TipoLancamento.Receber, Valor = 9_999m, ContaFinanceiraId = caixa.Id },
            new() { Descricao = "Outra conta", Tipo = TipoLancamento.Receber, Valor = 777m, Pago = true, ContaFinanceiraId = outra.Id },
            new() { Descricao = "Com desconto", Tipo = TipoLancamento.Pagar, Valor = 100m, ValorPago = 90m, Pago = true, ContaFinanceiraId = caixa.Id },
        };
        Assert.Equal(1_000m + 5_000m - 250m - 90m, Saldos.Calcular(caixa, lancamentos));
    }

    [Fact]
    public void Repasse_do_consignado_tira_percentual_da_loja_e_despesas_do_dono()
    {
        Assert.Equal(45_400m, Saldos.RepasseConsignado(50_000m, 8m, 600m));
    }

    [Fact]
    public void Baixa_guarda_valor_pago_so_quando_diferente_e_estorno_limpa()
    {
        var l = new Lancamento { Descricao = "x", Valor = 100m };
        var conta = Guid.NewGuid();
        l.Baixar(new DateOnly(2026, 12, 8), 100m, conta, null);
        Assert.True(l.Pago);
        Assert.Null(l.ValorPago);
        Assert.Equal(conta, l.ContaFinanceiraId);

        l.Estornar();
        Assert.False(l.Pago);
        Assert.Null(l.ContaFinanceiraId);

        l.Baixar(new DateOnly(2026, 12, 8), 95m, conta, null);
        Assert.Equal(95m, l.ValorEfetivo);
    }

    [Fact]
    public void Vencido_so_se_aberto_e_antes_de_hoje()
    {
        var hoje = new DateOnly(2026, 12, 8);
        Assert.True(new Lancamento { Descricao = "a", Vencimento = hoje.AddDays(-1) }.Vencido(hoje));
        Assert.False(new Lancamento { Descricao = "b", Vencimento = hoje }.Vencido(hoje));
        Assert.False(new Lancamento { Descricao = "c", Vencimento = hoje.AddDays(-1), Pago = true }.Vencido(hoje));
    }
}
