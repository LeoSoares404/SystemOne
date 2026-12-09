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
}
