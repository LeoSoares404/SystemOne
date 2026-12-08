using SystemOne.Domain.Funcionarios;

namespace SystemOne.Tests;

public class FuncionarioTests
{
    private static Funcionario Vendedor(TipoComissao tipo, decimal? valor) =>
        new() { Nome = "Vendedor", TipoComissao = tipo, ValorComissao = valor };

    [Fact]
    public void Comissao_fixa_por_carro_como_na_Castelo()
    {
        Assert.Equal(250m, Vendedor(TipoComissao.ValorFixo, 250m).CalcularComissao(45_900m));
    }

    [Fact]
    public void Comissao_percentual_sobre_a_venda_como_na_loja_do_primo()
    {
        Assert.Equal(2_295m, Vendedor(TipoComissao.Percentual, 5m).CalcularComissao(45_900m));
    }

    [Fact]
    public void Sem_comissao_e_zero()
    {
        Assert.Equal(0m, Vendedor(TipoComissao.Nenhuma, 999m).CalcularComissao(45_900m));
    }

    [Fact]
    public void Informar_na_venda_recebe_comissao_mas_sem_sugestao()
    {
        var f = Vendedor(TipoComissao.InformarNaVenda, 250m);
        Assert.True(f.RecebeComissao);
        Assert.False(f.TemComissaoPadrao);
        Assert.Equal(0m, f.CalcularComissao(45_900m));

        f.Normalizar();
        Assert.Null(f.ValorComissao);
    }

    [Fact]
    public void Sem_comissao_nao_aparece_como_vendedor()
    {
        Assert.False(Vendedor(TipoComissao.Nenhuma, null).RecebeComissao);
        Assert.True(Vendedor(TipoComissao.ValorFixo, 250m).RecebeComissao);
    }

    [Fact]
    public void Normalizar_limpa_valor_de_comissao_quando_nao_tem_comissao()
    {
        var f = Vendedor(TipoComissao.Nenhuma, 250m);
        f.Nome = "  João   da Silva ";
        f.Cpf = "529.982.247-25";
        f.Normalizar();

        Assert.Null(f.ValorComissao);
        Assert.Equal("João da Silva", f.Nome);
        Assert.Equal("52998224725", f.Cpf);
    }

    [Fact]
    public void Ferias_contam_o_primeiro_e_o_ultimo_dia()
    {
        var ferias = new FeriasFuncionario { Inicio = new DateOnly(2026, 1, 5), Fim = new DateOnly(2026, 2, 3) };
        Assert.Equal(30, ferias.Dias);
    }

    [Fact]
    public void Desligado_nao_esta_ativo()
    {
        var f = Vendedor(TipoComissao.Nenhuma, null);
        Assert.True(f.Ativo);
        f.DataDesligamento = new DateOnly(2026, 12, 1);
        Assert.False(f.Ativo);
    }
}
