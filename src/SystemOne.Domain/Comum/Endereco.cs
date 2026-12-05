namespace SystemOne.Domain.Comum;

/// <summary>
/// Endereço reutilizado por Loja, Funcionário, Cliente e Fornecedor.
/// No banco ele NÃO vira uma tabela: é um "Owned Type" do EF Core,
/// então as colunas ficam dentro da tabela de quem o usa
/// (ex.: Endereco_Cep, Endereco_Cidade...).
/// </summary>
public class Endereco
{
    public string? Cep { get; set; }
    public string? Logradouro { get; set; }
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cidade { get; set; }

    /// <summary>Sigla do estado, ex.: "MS".</summary>
    public string? Uf { get; set; }
}
