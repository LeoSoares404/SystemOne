using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Plataforma;

// =====================================================================
// Financeiro da própria Origin Systems (só o admin da plataforma vê):
// o que a empresa gasta para manter o sistema (servidor, APIs, domínio, IA...).
// As entradas são as faturas pagas pelos clientes (Assinaturas).
// Não é dado de loja: herda de EntidadeBase, sem filtro de loja.
// =====================================================================

public enum CategoriaDespesaPlataforma
{
    Servidor = 1,
    Dominio = 2,
    ApiConsultaPlaca = 3,
    InteligenciaArtificial = 4,
    Contabilidade = 5,
    Impostos = 6,
    Software = 7,
    Marketing = 8,
    Pessoal = 9,
    Outros = 99
}

public enum FrequenciaContaFixa
{
    Mensal = 1,
    Anual = 2
}

/// <summary>Como uma despesa está: o que o admin precisa ver de relance.</summary>
public enum SituacaoDespesa
{
    EmDia = 1,
    VenceLogo = 2,   // vence nos próximos dias
    Vencida = 3,
    Paga = 4
}

/// <summary>
/// Conta fixa: se repete todo mês (ou todo ano) e gera as despesas sozinha.
/// Ex.: servidor R$ 70 todo dia 5; domínio R$ 40 todo março.
/// </summary>
public class ContaFixa : EntidadeBase
{
    public required string Descricao { get; set; }
    public string? Fornecedor { get; set; }
    public CategoriaDespesaPlataforma Categoria { get; set; }

    /// <summary>Valor previsto. Conta variável (ex.: API cobrada por uso): o valor de cada mês é ajustado na despesa.</summary>
    public decimal Valor { get; set; }

    public FrequenciaContaFixa Frequencia { get; set; } = FrequenciaContaFixa.Mensal;

    /// <summary>Dia do vencimento (1 a 28).</summary>
    public int DiaVencimento { get; set; } = 10;

    /// <summary>Mês do vencimento, só para conta anual (1 a 12).</summary>
    public int? MesVencimento { get; set; }

    /// <summary>Primeiro vencimento possível.</summary>
    public DateOnly Inicio { get; set; }

    /// <summary>Último vencimento (ex.: contrato com fim). Vazio = sem fim.</summary>
    public DateOnly? Fim { get; set; }

    public bool Ativa { get; set; } = true;
    public string? Observacao { get; set; }
    public bool Excluido { get; set; }

    /// <summary>Vencimentos desta conta entre duas datas (inclusive), respeitando início, fim e frequência.</summary>
    public IEnumerable<DateOnly> Vencimentos(DateOnly de, DateOnly ate)
    {
        var dia = Math.Clamp(DiaVencimento, 1, 28);
        var desde = de > Inicio ? de : Inicio;
        for (var m = new DateOnly(desde.Year, desde.Month, 1); m <= ate; m = m.AddMonths(1))
        {
            if (Frequencia == FrequenciaContaFixa.Anual && m.Month != (MesVencimento ?? Inicio.Month)) continue;
            var v = new DateOnly(m.Year, m.Month, dia);
            if (v < desde || v > ate) continue;
            if (Fim is not null && v > Fim) yield break;
            yield return v;
        }
    }
}

/// <summary>Uma conta a pagar da Origin: avulsa ou gerada por uma conta fixa.</summary>
public class DespesaPlataforma : EntidadeBase
{
    public required string Descricao { get; set; }
    public string? Fornecedor { get; set; }
    public CategoriaDespesaPlataforma Categoria { get; set; }
    public decimal Valor { get; set; }
    public DateOnly Vencimento { get; set; }

    public bool Paga { get; set; }
    public DateOnly? PagaEm { get; set; }
    /// <summary>Quanto foi pago de fato (juros, desconto). Vazio = o valor.</summary>
    public decimal? ValorPago { get; set; }
    public string? FormaPagamento { get; set; }
    public string? Observacao { get; set; }

    /// <summary>Conta fixa que gerou esta despesa (vazio = avulsa).</summary>
    public Guid? ContaFixaId { get; set; }

    public bool Excluido { get; set; }

    public decimal ValorEfetivo => Paga ? ValorPago ?? Valor : Valor;

    /// <summary>Quantos dias antes do vencimento a conta passa a "vence logo".</summary>
    public const int DiasAviso = 7;

    public SituacaoDespesa Situacao(DateOnly hoje) =>
        Paga ? SituacaoDespesa.Paga
        : Vencimento < hoje ? SituacaoDespesa.Vencida
        : Vencimento.DayNumber - hoje.DayNumber <= DiasAviso ? SituacaoDespesa.VenceLogo
        : SituacaoDespesa.EmDia;

    public int DiasAtraso(DateOnly hoje) => !Paga && Vencimento < hoje ? hoje.DayNumber - Vencimento.DayNumber : 0;

    public void Pagar(DateOnly data, decimal? valorPago, string? forma)
    {
        Paga = true;
        PagaEm = data;
        ValorPago = valorPago is { } v && v != Valor ? Math.Round(v, 2) : null;
        FormaPagamento = string.IsNullOrWhiteSpace(forma) ? null : forma.Trim();
    }

    public void Estornar()
    {
        Paga = false;
        PagaEm = null;
        ValorPago = null;
        FormaPagamento = null;
    }

    /// <summary>Despesa do vencimento de uma conta fixa.</summary>
    public static DespesaPlataforma DaContaFixa(ContaFixa c, DateOnly vencimento) => new()
    {
        Descricao = c.Descricao,
        Fornecedor = c.Fornecedor,
        Categoria = c.Categoria,
        Valor = c.Valor,
        Vencimento = vencimento,
        ContaFixaId = c.Id
    };
}
