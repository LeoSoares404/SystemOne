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
/// Fatura mensal de uma loja para a Origin Systems: mensalidade + consultas de placa do mês − desconto.
/// Não é dado da loja (a loja não vê nem mexe): só o administrador da plataforma.
/// Por isso herda de EntidadeBase, não de EntidadeDaLoja.
/// </summary>
public class FaturaLoja : EntidadeBase
{
    public Guid LojaId { get; set; }

    /// <summary>Mês de referência (sempre o dia 1).</summary>
    public DateOnly Competencia { get; set; }
    public DateOnly Vencimento { get; set; }

    public decimal Mensalidade { get; set; }
    public int ConsultasPlaca { get; set; }
    public decimal PrecoConsultaPlaca { get; set; }
    public decimal ValorConsultas => Math.Round(ConsultasPlaca * PrecoConsultaPlaca, 2);
    public decimal Desconto { get; set; }
    public decimal Total => Math.Max(0, Mensalidade + ValorConsultas - Desconto);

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

/// <summary>Regras da cobrança mensal das lojas.</summary>
public static class Cobranca
{
    public static DateOnly Competencia(DateOnly data) => new(data.Year, data.Month, 1);

    /// <summary>Vencimento no mês da competência, no dia combinado (1 a 28).</summary>
    public static DateOnly Vencimento(DateOnly competencia, int dia) =>
        new(competencia.Year, competencia.Month, Math.Clamp(dia, 1, 28));

    /// <summary>A loja deve ter fatura nesta competência? Ativa, com algo a cobrar e já dentro do período de cobrança.</summary>
    public static bool Cobra(Loja loja, DateOnly competencia, int consultas) =>
        loja.Ativa
        && (loja.Mensalidade > 0 || (consultas > 0 && loja.PrecoConsultaPlaca > 0))
        && (loja.CobrancaDesde is null || Competencia(loja.CobrancaDesde.Value) <= competencia);

    /// <summary>Monta a fatura do mês a partir do plano atual da loja e das consultas de placa do mês.</summary>
    public static FaturaLoja Gerar(Loja loja, DateOnly competencia, int consultas) => new()
    {
        LojaId = loja.Id,
        Competencia = Competencia(competencia),
        Vencimento = Vencimento(Competencia(competencia), loja.DiaVencimento),
        Mensalidade = loja.Mensalidade,
        ConsultasPlaca = consultas,
        PrecoConsultaPlaca = loja.PrecoConsultaPlaca
    };

    /// <summary>Atualiza uma fatura em aberto com as consultas feitas até agora (o mês pode não ter acabado).</summary>
    public static void AtualizarConsultas(FaturaLoja fatura, int consultas)
    {
        if (fatura.Status != StatusFatura.Aberta) return;
        fatura.ConsultasPlaca = consultas;
    }
}
