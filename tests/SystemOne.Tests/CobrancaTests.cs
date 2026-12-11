using SystemOne.Domain.Assinaturas;
using SystemOne.Domain.Lojas;

namespace SystemOne.Tests;

public class CobrancaTests
{
    private static Loja Loja(decimal mensalidade = 300m, decimal precoConsulta = 0.5m, int dia = 10, DateOnly? desde = null, bool ativa = true) => new()
    {
        NomeFantasia = "Castelo", Mensalidade = mensalidade, PrecoConsultaPlaca = precoConsulta,
        DiaVencimento = dia, CobrancaDesde = desde, Ativa = ativa
    };

    [Fact]
    public void Fatura_soma_mensalidade_e_consultas_menos_desconto()
    {
        var f = Cobranca.Gerar(Loja(), new DateOnly(2026, 12, 15), consultas: 30);
        f.Desconto = 20m;
        Assert.Equal(new DateOnly(2026, 12, 1), f.Competencia);
        Assert.Equal(new DateOnly(2026, 12, 10), f.Vencimento);
        Assert.Equal(15m, f.ValorConsultas);
        Assert.Equal(295m, f.Total);
    }

    [Fact]
    public void Desconto_maior_que_o_valor_nao_deixa_total_negativo()
    {
        var f = Cobranca.Gerar(Loja(mensalidade: 100m, precoConsulta: 0), new DateOnly(2026, 12, 1), 0);
        f.Desconto = 150m;
        Assert.Equal(0m, f.Total);
    }

    [Fact]
    public void Nao_cobra_loja_inativa_sem_valor_ou_antes_do_inicio()
    {
        var dez = new DateOnly(2026, 12, 1);
        Assert.False(Cobranca.Cobra(Loja(ativa: false), dez, 0));
        Assert.False(Cobranca.Cobra(Loja(mensalidade: 0, precoConsulta: 0.5m), dez, 0));
        Assert.True(Cobranca.Cobra(Loja(mensalidade: 0, precoConsulta: 0.5m), dez, 3));
        Assert.False(Cobranca.Cobra(Loja(desde: new DateOnly(2027, 1, 15)), dez, 0));
        Assert.True(Cobranca.Cobra(Loja(desde: new DateOnly(2026, 12, 20)), dez, 0));
    }

    [Fact]
    public void Atraso_conta_so_fatura_aberta_vencida()
    {
        var f = Cobranca.Gerar(Loja(dia: 10), new DateOnly(2026, 12, 1), 0);
        var hoje = new DateOnly(2026, 12, 15);
        Assert.True(f.Vencida(hoje));
        Assert.Equal(5, f.DiasAtraso(hoje));
        f.Pagar(hoje, "Pix");
        Assert.False(f.Vencida(hoje));
        Assert.Equal(0, f.DiasAtraso(hoje));
        f.Reabrir();
        Assert.Equal(StatusFatura.Aberta, f.Status);
        Assert.Null(f.PagaEm);
    }

    [Fact]
    public void Consultas_so_atualizam_fatura_em_aberto()
    {
        var f = Cobranca.Gerar(Loja(), new DateOnly(2026, 12, 1), 2);
        Cobranca.AtualizarConsultas(f, 5);
        Assert.Equal(5, f.ConsultasPlaca);
        f.Pagar(new DateOnly(2026, 12, 9), null);
        Cobranca.AtualizarConsultas(f, 9);
        Assert.Equal(5, f.ConsultasPlaca);
    }

    [Fact]
    public void Dia_de_vencimento_fica_entre_1_e_28()
    {
        Assert.Equal(new DateOnly(2027, 2, 28), Cobranca.Vencimento(new DateOnly(2027, 2, 1), 31));
        Assert.Equal(new DateOnly(2027, 2, 1), Cobranca.Vencimento(new DateOnly(2027, 2, 1), 0));
    }
}
