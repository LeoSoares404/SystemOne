using SystemOne.Domain.Veiculos;

namespace SystemOne.Tests;

/// <summary>Regras de custo, lucro e margem do veículo.</summary>
public class VeiculoTests
{
    private static Veiculo NovoVeiculo() => new()
    {
        Marca = "chevrolet",
        Modelo = "  ONIX HATCH LT 1.0  ",
        AnoFabricacao = 2016,
        AnoModelo = 2017,
        DataEntrada = new DateOnly(2026, 12, 1)
    };

    private static VeiculoDespesa Despesa(decimal valor, PagadorDespesa pagador = PagadorDespesa.Loja) =>
        new() { Descricao = "teste", Valor = valor, Pagador = pagador };

    [Fact]
    public void Proprio_custo_e_compra_mais_despesas_da_loja()
    {
        var v = NovoVeiculo();
        v.PrecoCompra = 40_000m;
        v.PrecoVenda = 45_900m;
        v.Despesas.Add(Despesa(1_200m));
        v.Despesas.Add(Despesa(300m));
        v.Despesas.Add(Despesa(500m, PagadorDespesa.Proprietario)); // não entra no custo da loja

        Assert.Equal(41_500m, v.CustoTotal);
        Assert.Equal(4_400m, v.LucroPrevisto);
        Assert.Equal(9.59m, v.MargemPercentual);
    }

    [Fact]
    public void Consignado_lucro_e_a_comissao_menos_despesas_da_loja()
    {
        var v = NovoVeiculo();
        v.Operacao = OperacaoVeiculo.Consignado;
        v.PrecoCompra = 99_999m;          // ignorado: o carro não é da loja
        v.PrecoVenda = 50_000m;
        v.ComissaoLojaPercentual = 5m;
        v.Despesas.Add(Despesa(200m));

        Assert.Equal(200m, v.CustoTotal);
        Assert.Equal(2_300m, v.LucroPrevisto); // 5% de 50.000 = 2.500 - 200
    }

    [Fact]
    public void Sem_preco_de_compra_nao_calcula_lucro_de_carro_proprio()
    {
        var v = NovoVeiculo();
        v.PrecoVenda = 45_900m;

        Assert.Null(v.LucroPrevisto);
        Assert.Null(v.MargemPercentual);
    }

    [Fact]
    public void Despesa_excluida_nao_entra_no_custo()
    {
        var v = NovoVeiculo();
        v.PrecoCompra = 10_000m;
        var apagada = Despesa(1_000m);
        apagada.Excluido = true;
        v.Despesas.Add(apagada);

        Assert.Equal(10_000m, v.CustoTotal);
    }

    [Fact]
    public void Dias_em_estoque_param_na_data_da_venda()
    {
        var v = NovoVeiculo();

        Assert.Equal(6, v.DiasEmEstoque(new DateOnly(2026, 12, 7)));

        v.DataVenda = new DateOnly(2026, 12, 4);
        Assert.Equal(3, v.DiasEmEstoque(new DateOnly(2026, 12, 30)));
    }

    [Fact]
    public void Normalizar_padroniza_placa_chassi_marca_e_opcionais()
    {
        var v = NovoVeiculo();
        v.Placa = "abc-1d23";
        v.Chassi = " 9bg kt48v0 hg123456 ";
        v.Renavam = "0012.345.678-9";
        v.Opcionais = ["Ar-condicionado", " ar-condicionado ", "", "Multimídia"];

        v.Normalizar();

        Assert.Equal("ABC1D23", v.Placa);
        Assert.Equal("9BGKT48V0HG123456", v.Chassi);
        Assert.Equal("00123456789", v.Renavam);
        Assert.Equal("CHEVROLET", v.Marca);
        Assert.Equal("ONIX HATCH LT 1.0", v.Modelo);
        Assert.Equal(["Ar-condicionado", "Multimídia"], v.Opcionais);
    }

    [Fact]
    public void Ano_formatado_no_padrao_das_lojas()
    {
        Assert.Equal("16/17", NovoVeiculo().AnoFormatado);
    }
}
