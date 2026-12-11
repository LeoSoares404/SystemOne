using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Lojas;

/// <summary>
/// A loja é o "tenant" (o apartamento do prédio).
/// Ela não herda de EntidadeDaLoja porque ela É a loja.
/// </summary>
public class Loja : EntidadeBase
{
    public required string NomeFantasia { get; set; }
    public string? RazaoSocial { get; set; }

    /// <summary>Somente números (14 dígitos).</summary>
    public string? Cnpj { get; set; }
    public string? InscricaoEstadual { get; set; }

    public Endereco Endereco { get; set; } = new();
    public string? Telefone { get; set; }
    public string? Email { get; set; }

    /// <summary>Logo usada no sistema e nos contratos (aponta para a tabela Arquivo, a ser criada).</summary>
    public Guid? LogoArquivoId { get; set; }

    /// <summary>Margem que a loja quer ganhar nos carros próprios. Usada no "preço sugerido" do estoque.</summary>
    public decimal MargemDesejadaPercentual { get; set; } = 15m;

    /// <summary>Se false, ninguém da loja consegue logar (ex.: cliente parou de pagar).</summary>
    public bool Ativa { get; set; } = true;

    // ===== Assinatura (o que a loja paga para a Origin Systems). Só o admin da plataforma vê e muda. =====

    /// <summary>Mensalidade do sistema. Zero = loja sem cobrança (teste, cortesia).</summary>
    public decimal Mensalidade { get; set; }

    /// <summary>Dia do vencimento da fatura (1 a 28, para existir em todo mês).</summary>
    public int DiaVencimento { get; set; } = 10;

    /// <summary>A partir de quando cobrar (primeiro mês com fatura). Vazio = desde já.</summary>
    public DateOnly? CobrancaDesde { get; set; }

    /// <summary>Quanto a loja paga por consulta de placa feita no mês (reaproveitada não conta).</summary>
    public decimal PrecoConsultaPlaca { get; set; }

    public string? ObservacaoCobranca { get; set; }
}
