using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Lojas;

/// <summary>
/// Empresa (CNPJ) dentro da loja. A maioria das lojas tem uma só (a principal).
/// Caso da Castelo: duas empresas no mesmo lugar, com o ESTOQUE junto e o FINANCEIRO separado.
/// - Cada veículo pertence a uma empresa; a venda e as contas do carro vão para a empresa dele.
/// - Clientes e funcionários são da loja (compartilhados).
/// - É o CNPJ da empresa que sai no contrato.
/// </summary>
public class Empresa : EntidadeDaLoja
{
    /// <summary>Nome curto que aparece no seletor do topo e nas listas (ex.: "Castelo Automóveis").</summary>
    public required string Nome { get; set; }
    public string? RazaoSocial { get; set; }

    /// <summary>Somente números (14 dígitos).</summary>
    public string? Cnpj { get; set; }
    public string? InscricaoEstadual { get; set; }

    public Endereco Endereco { get; set; } = new();
    public string? Telefone { get; set; }
    public string? Email { get; set; }

    /// <summary>A primeira empresa da loja. Fica com o que existia antes e é o padrão de cadastro novo.</summary>
    public bool Principal { get; set; }

    public bool Ativa { get; set; } = true;
}
