namespace SystemOne.Api.Auth;

/// <summary>Configurações do token, lidas da seção "Jwt" do appsettings.</summary>
public class JwtOptions
{
    public const string Secao = "Jwt";

    public string Emissor { get; set; } = "SystemOne";
    public string Audiencia { get; set; } = "SystemOne";

    /// <summary>
    /// Chave secreta de assinatura (mínimo 32 caracteres).
    /// Em produção vem de variável de ambiente, NUNCA do código ou do Git.
    /// </summary>
    public string Chave { get; set; } = string.Empty;

    /// <summary>Validade do token em horas (um dia de trabalho na loja).</summary>
    public int ValidadeHoras { get; set; } = 10;

    /// <summary>Validade quando o usuário marca "Manter conectado".</summary>
    public int ValidadeLembrarDias { get; set; } = 7;
}
