using SystemOne.Domain.Vendas;

namespace SystemOne.Tests;

public class VendaTests
{
    private static Venda Exemplo() => new()
    {
        ValorVenda = 50_000m,
        ComissaoValor = 250m,
        Despesas =
        [
            new VendaDespesa { Tipo = TipoDespesaVenda.Transferencia, Valor = 600m, Pagador = PagadorDespesaVenda.Cliente },
            new VendaDespesa { Tipo = TipoDespesaVenda.Ipva, Valor = 1_200m, Pagador = PagadorDespesaVenda.Loja },
        ],
        Trocas = [new VendaTroca { Marca = "FIAT", Modelo = "UNO", ValorAvaliado = 20_000m }],
        Pagamentos =
        [
            new VendaPagamento { Forma = FormaPagamento.Pix, Sinal = true, Valor = 5_000m, Pago = true },
            new VendaPagamento { Forma = FormaPagamento.Financiamento, Valor = 25_600m, Financeira = "Banco X", RetornoValor = 800m },
        ]
    };

    [Fact]
    public void Total_do_cliente_soma_so_as_despesas_dele()
    {
        var v = Exemplo();
        Assert.Equal(50_600m, v.TotalCliente);
        Assert.Equal(1_200m, v.TotalDespesasLoja);
    }

    [Fact]
    public void Falta_desconta_troca_e_pagamentos()
    {
        var v = Exemplo();
        Assert.Equal(0m, v.Falta);
        v.Pagamentos[1].Valor = 25_000m;
        Assert.Equal(600m, v.Falta);
    }

    [Fact]
    public void Recebido_conta_so_pagos_mais_troca()
    {
        Assert.Equal(25_000m, Exemplo().TotalRecebido);
    }

    [Fact]
    public void Lucro_tira_despesas_da_loja_e_comissao_e_soma_retorno()
    {
        // ganho do carro 8.000 − IPVA 1.200 − comissão 250 + retorno 800
        Assert.Equal(7_350m, Exemplo().Lucro(8_000m));
    }

    [Fact]
    public void Itens_excluidos_nao_entram_na_conta()
    {
        var v = Exemplo();
        v.Pagamentos[0].Excluido = true;
        Assert.Equal(5_000m, v.Falta);
        Assert.False(v.TemSinalPago);
    }

    [Fact]
    public void So_em_negociacao_ou_reservada_esta_aberta()
    {
        Assert.True(new Venda { Status = StatusVenda.Reservada }.Aberta);
        Assert.False(new Venda { Status = StatusVenda.Concluida }.Aberta);
    }
}
