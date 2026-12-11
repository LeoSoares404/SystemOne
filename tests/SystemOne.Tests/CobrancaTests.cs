using SystemOne.Domain.Assinaturas;
using SystemOne.Domain.Lojas;

namespace SystemOne.Tests;

public class CobrancaTests
{
    private static Empresa Empresa(decimal mensalidade = 300m, decimal precoConsulta = 0.5m, int dia = 10, DateOnly? desde = null,
        bool ativa = true, decimal precoVoz = 0m) => new()
    {
        LojaId = Guid.NewGuid(), Nome = "Castelo Automóveis", Mensalidade = mensalidade, PrecoConsultaPlaca = precoConsulta,
        PrecoComandoVoz = precoVoz, DiaVencimento = dia, CobrancaDesde = desde, Ativa = ativa
    };

    [Fact]
    public void Fatura_do_CNPJ_soma_mensalidade_e_consumo_menos_desconto()
    {
        var e = Empresa(precoVoz: 0.1m);
        var f = Cobranca.Gerar(e, new DateOnly(2026, 12, 15), new ConsumoMes(30, 50));
        f.Desconto = 20m;
        Assert.Equal(e.Id, f.EmpresaId);
        Assert.Equal(e.LojaId, f.LojaId);
        Assert.Equal(new DateOnly(2026, 12, 1), f.Competencia);
        Assert.Equal(new DateOnly(2026, 12, 10), f.Vencimento);
        Assert.Equal(15m, f.ValorConsultas);
        Assert.Equal(5m, f.ValorComandosVoz);
        Assert.Equal(300m, f.Total);
    }

    [Fact]
    public void Desconto_maior_que_o_valor_nao_deixa_total_negativo()
    {
        var f = Cobranca.Gerar(Empresa(mensalidade: 100m, precoConsulta: 0), new DateOnly(2026, 12, 1), ConsumoMes.Zero);
        f.Desconto = 150m;
        Assert.Equal(0m, f.Total);
    }

    [Fact]
    public void Nao_cobra_cliente_ou_empresa_inativos_sem_valor_ou_antes_do_inicio()
    {
        var dez = new DateOnly(2026, 12, 1);
        Assert.False(Cobranca.Cobra(Empresa(), clienteAtivo: false, dez, ConsumoMes.Zero));
        Assert.False(Cobranca.Cobra(Empresa(ativa: false), true, dez, ConsumoMes.Zero));
        Assert.False(Cobranca.Cobra(Empresa(mensalidade: 0), true, dez, ConsumoMes.Zero));
        Assert.True(Cobranca.Cobra(Empresa(mensalidade: 0), true, dez, new ConsumoMes(3, 0)));
        Assert.False(Cobranca.Cobra(Empresa(desde: new DateOnly(2027, 1, 15)), true, dez, ConsumoMes.Zero));
        Assert.True(Cobranca.Cobra(Empresa(desde: new DateOnly(2026, 12, 20)), true, dez, ConsumoMes.Zero));
    }

    [Fact]
    public void Atraso_conta_so_fatura_aberta_vencida()
    {
        var f = Cobranca.Gerar(Empresa(dia: 10), new DateOnly(2026, 12, 1), ConsumoMes.Zero);
        var hoje = new DateOnly(2026, 12, 15);
        Assert.True(f.Vencida(hoje));
        Assert.Equal(5, f.DiasAtraso(hoje));
        f.Pagar(hoje, "Pix");
        Assert.False(f.Vencida(hoje));
        f.Reabrir();
        Assert.Equal(StatusFatura.Aberta, f.Status);
        Assert.Null(f.PagaEm);
    }

    [Fact]
    public void Consumo_so_atualiza_fatura_em_aberto()
    {
        var f = Cobranca.Gerar(Empresa(), new DateOnly(2026, 12, 1), new ConsumoMes(2, 0));
        Cobranca.AtualizarConsumo(f, new ConsumoMes(5, 1));
        Assert.Equal(5, f.ConsultasPlaca);
        f.Pagar(new DateOnly(2026, 12, 9), null);
        Cobranca.AtualizarConsumo(f, new ConsumoMes(9, 9));
        Assert.Equal(5, f.ConsultasPlaca);
    }

    [Fact]
    public void Dia_de_vencimento_fica_entre_1_e_28()
    {
        Assert.Equal(new DateOnly(2027, 2, 28), Cobranca.Vencimento(new DateOnly(2027, 2, 1), 31));
        Assert.Equal(new DateOnly(2027, 2, 1), Cobranca.Vencimento(new DateOnly(2027, 2, 1), 0));
    }
}
