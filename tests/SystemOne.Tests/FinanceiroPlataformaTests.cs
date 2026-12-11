using SystemOne.Domain.Plataforma;

namespace SystemOne.Tests;

public class FinanceiroPlataformaTests
{
    private static ContaFixa Servidor(FrequenciaContaFixa f = FrequenciaContaFixa.Mensal, int dia = 5, int? mes = null,
        DateOnly? inicio = null, DateOnly? fim = null) => new()
    {
        Descricao = "Servidor", Categoria = CategoriaDespesaPlataforma.Servidor, Valor = 70m,
        Frequencia = f, DiaVencimento = dia, MesVencimento = mes, Inicio = inicio ?? new DateOnly(2026, 12, 1), Fim = fim
    };

    [Fact]
    public void Conta_mensal_vence_todo_mes_a_partir_do_inicio()
    {
        var v = Servidor(inicio: new DateOnly(2026, 12, 10)).Vencimentos(new DateOnly(2026, 11, 1), new DateOnly(2027, 2, 28)).ToArray();
        // dia 5 de dezembro é antes do início (10/12): começa em janeiro
        Assert.Equal(new[] { new DateOnly(2027, 1, 5), new DateOnly(2027, 2, 5) }, v);
    }

    [Fact]
    public void Conta_anual_vence_so_no_mes_combinado()
    {
        var v = Servidor(FrequenciaContaFixa.Anual, dia: 20, mes: 3, inicio: new DateOnly(2026, 1, 1))
            .Vencimentos(new DateOnly(2026, 1, 1), new DateOnly(2027, 12, 31)).ToArray();
        Assert.Equal(new[] { new DateOnly(2026, 3, 20), new DateOnly(2027, 3, 20) }, v);
    }

    [Fact]
    public void Conta_com_fim_para_de_gerar()
    {
        var v = Servidor(fim: new DateOnly(2027, 1, 31)).Vencimentos(new DateOnly(2026, 12, 1), new DateOnly(2027, 6, 30)).ToArray();
        Assert.Equal(2, v.Length);
    }

    [Fact]
    public void Situacao_em_dia_vence_logo_vencida_e_paga()
    {
        var hoje = new DateOnly(2026, 12, 11);
        DespesaPlataforma D(DateOnly venc) => new() { Descricao = "x", Valor = 10m, Vencimento = venc };
        Assert.Equal(SituacaoDespesa.EmDia, D(new DateOnly(2026, 12, 30)).Situacao(hoje));
        Assert.Equal(SituacaoDespesa.VenceLogo, D(new DateOnly(2026, 12, 18)).Situacao(hoje));
        Assert.Equal(SituacaoDespesa.VenceLogo, D(hoje).Situacao(hoje));
        var vencida = D(new DateOnly(2026, 12, 8));
        Assert.Equal(SituacaoDespesa.Vencida, vencida.Situacao(hoje));
        Assert.Equal(3, vencida.DiasAtraso(hoje));
        vencida.Pagar(hoje, 12m, "Pix");
        Assert.Equal(SituacaoDespesa.Paga, vencida.Situacao(hoje));
        Assert.Equal(12m, vencida.ValorEfetivo);
        vencida.Estornar();
        Assert.Equal(SituacaoDespesa.Vencida, vencida.Situacao(hoje));
    }

    [Fact]
    public void Despesa_da_conta_fixa_copia_os_dados()
    {
        var c = Servidor();
        var d = DespesaPlataforma.DaContaFixa(c, new DateOnly(2026, 12, 5));
        Assert.Equal(c.Id, d.ContaFixaId);
        Assert.Equal(70m, d.Valor);
        Assert.Equal(CategoriaDespesaPlataforma.Servidor, d.Categoria);
    }
}
