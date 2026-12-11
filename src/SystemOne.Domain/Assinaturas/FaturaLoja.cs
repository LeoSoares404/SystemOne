using SystemOne.Domain.Comum;
using SystemOne.Domain.Lojas;

namespace SystemOne.Domain.Assinaturas;

public enum StatusFatura
{
    Aberta = 1,
    Paga = 2,
    Cancelada = 3
}

/// <summary>
/// Fatura mensal de UMA empresa (CNPJ) para a Origin Systems:
/// mensalidade + consumo do mês (consultas de placa, comandos de voz da IA) − desconto.
/// Cliente com duas empresas (ex.: Alex/Castelo) recebe duas faturas, uma por CNPJ.
/// Não é dado da loja (a loja não vê nem mexe): só o administrador da plataforma.
/// </summary>
public class FaturaLoja : EntidadeBase
{
    /// <summary>O cliente (a loja do sistema) dono da empresa.</summary>
    public Guid LojaId { get; set; }

    /// <summary>O CNPJ cobrado.</summary>
    public Guid EmpresaId { get; set; }

    /// <summary>Mês de referência (sempre o dia 1).</summary>
    public DateOnly Competencia { get; set; }
    public DateOnly Vencimento { get; set; }

    public decimal Mensalidade { get; set; }

    public int ConsultasPlaca { get; set; }
    public decimal PrecoConsultaPlaca { get; set; }
    public decimal ValorConsultas => Math.Round(ConsultasPlaca * PrecoConsultaPlaca, 2);

    /// <summary>Comandos de voz da IA (app). Fica zerado até o recurso existir.</summary>
    public int ComandosVoz { get; set; }
    public decimal PrecoComandoVoz { get; set; }
    public decimal ValorComandosVoz => Math.Round(ComandosVoz * PrecoComandoVoz, 2);

    public decimal Consumo => ValorConsultas + ValorComandosVoz;
    public decimal Desconto { get; set; }
    public decimal Total => Math.Max(0, Mensalidade + Consumo - Desconto);

    public StatusFatura Status { get; set; } = StatusFatura.Aberta;
    public DateOnly? PagaEm { get; set; }
    public string? FormaPagamento { get; set; }
    public string? Observacao { get; set; }

    public bool Excluido { get; set; }

    public bool Vencida(DateOnly hoje) => Status == StatusFatura.Aberta && Vencimento < hoje;
    public int DiasAtraso(DateOnly hoje) => Vencida(hoje) ? hoje.DayNumber - Vencimento.DayNumber : 0;

    public void Pagar(DateOnly data, string? forma)
    {
        if (Status == StatusFatura.Cancelada) throw new InvalidOperationException("Fatura cancelada não pode ser paga.");
        Status = StatusFatura.Paga;
        PagaEm = data;
        FormaPagamento = string.IsNullOrWhiteSpace(forma) ? null : forma.Trim();
    }

    public void Reabrir()
    {
        Status = StatusFatura.Aberta;
        PagaEm = null;
        FormaPagamento = null;
    }
}

/// <summary>Consumo de uma empresa no mês (o que gera cobrança além da mensalidade).</summary>
public record ConsumoMes(int ConsultasPlaca, int ComandosVoz)
{
    public static readonly ConsumoMes Zero = new(0, 0);
}

/// <summary>Regras da cobrança mensal: uma fatura por empresa (CNPJ).</summary>
public static class Cobranca
{
    public static DateOnly Competencia(DateOnly data) => new(data.Year, data.Month, 1);

    /// <summary>Vencimento no mês da competência, no dia combinado (1 a 28).</summary>
    public static DateOnly Vencimento(DateOnly competencia, int dia) =>
        new(competencia.Year, competencia.Month, Math.Clamp(dia, 1, 28));

    /// <summary>Valor do consumo pelo preço do plano da empresa.</summary>
    public static decimal ValorConsumo(Empresa e, ConsumoMes c) =>
        Math.Round(c.ConsultasPlaca * e.PrecoConsultaPlaca + c.ComandosVoz * e.PrecoComandoVoz, 2);

    /// <summary>A empresa deve ter fatura nesta competência? Cliente e empresa ativos, algo a cobrar, já no período de cobrança.</summary>
    public static bool Cobra(Empresa empresa, bool clienteAtivo, DateOnly competencia, ConsumoMes consumo) =>
        clienteAtivo && empresa.Ativa
        && (empresa.Mensalidade > 0 || ValorConsumo(empresa, consumo) > 0)
        && (empresa.CobrancaDesde is null || Competencia(empresa.CobrancaDesde.Value) <= competencia);

    /// <summary>Monta a fatura do mês a partir do plano atual da empresa e do consumo do mês.</summary>
    public static FaturaLoja Gerar(Empresa empresa, DateOnly competencia, ConsumoMes consumo) => new()
    {
        LojaId = empresa.LojaId,
        EmpresaId = empresa.Id,
        Competencia = Competencia(competencia),
        Vencimento = Vencimento(Competencia(competencia), empresa.DiaVencimento),
        Mensalidade = empresa.Mensalidade,
        ConsultasPlaca = consumo.ConsultasPlaca,
        PrecoConsultaPlaca = empresa.PrecoConsultaPlaca,
        ComandosVoz = consumo.ComandosVoz,
        PrecoComandoVoz = empresa.PrecoComandoVoz
    };

    /// <summary>Atualiza uma fatura em aberto com o consumo feito até agora (o mês pode não ter acabado).</summary>
    public static void AtualizarConsumo(FaturaLoja fatura, ConsumoMes consumo)
    {
        if (fatura.Status != StatusFatura.Aberta) return;
        fatura.ConsultasPlaca = consumo.ConsultasPlaca;
        fatura.ComandosVoz = consumo.ComandosVoz;
    }
}
