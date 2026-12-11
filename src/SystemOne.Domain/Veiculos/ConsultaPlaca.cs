using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Veiculos;

/// <summary>
/// Registro de cada consulta de placa feita pela loja (quem, quando, quanto custou e o que voltou).
/// Serve para reaproveitar a mesma placa por 30 dias sem pagar de novo e para cobrar as consultas da loja.
/// Guarda só dados do VEÍCULO: a consulta básica não traz dados pessoais do dono.
/// </summary>
public class ConsultaPlaca : EntidadeDaLoja
{
    public required string Placa { get; set; }
    public DateTime ConsultadaEm { get; set; }
    public Guid? UsuarioId { get; set; }
    public string? UsuarioNome { get; set; }

    public bool Encontrado { get; set; }

    /// <summary>Quanto o fornecedor cobrou (null quando a consulta foi grátis).</summary>
    public decimal? Preco { get; set; }
    public bool Gratis { get; set; }

    /// <summary>Empresa (CNPJ) que fez a consulta: é na fatura dela que a consulta é cobrada.</summary>
    public Guid? EmpresaId { get; set; }

    /// <summary>Id da consulta no fornecedor (para conferir com o extrato deles).</summary>
    public string? IdFornecedor { get; set; }

    /// <summary>Resultado já convertido para o formato do SystemOne (JSON).</summary>
    public string? Dados { get; set; }

    public const int DiasReaproveitamento = 30;

    /// <summary>Placa só com letras e números, maiúscula: "abc-1d23" → "ABC1D23".</summary>
    public static string NormalizarPlaca(string? placa) =>
        new string((placa ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    public static bool PlacaValida(string placa) =>
        placa.Length == 7 &&
        char.IsAsciiLetterUpper(placa[0]) && char.IsAsciiLetterUpper(placa[1]) && char.IsAsciiLetterUpper(placa[2]) &&
        char.IsAsciiDigit(placa[3]) && char.IsAsciiLetterOrDigit(placa[4]) &&
        char.IsAsciiDigit(placa[5]) && char.IsAsciiDigit(placa[6]);
}
