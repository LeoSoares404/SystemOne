using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Usuarios;

/// <summary>
/// Quem FAZ LOGIN. O usuário não pertence a uma loja: ele tem VÍNCULOS (UsuarioLoja).
/// Hoje cada pessoa tem um vínculo só; no futuro o dono de duas lojas (ex.: Alex, com dois CNPJ)
/// terá dois vínculos com o mesmo login.
///
/// Não confundir com Funcionário: vendedor é funcionário e pode nem ter login.
/// </summary>
public class Usuario : EntidadeBase
{
    public required string Nome { get; set; }

    /// <summary>Usado como login. Único no sistema todo (guardado em minúsculas).</summary>
    public required string Email { get; set; }

    /// <summary>NUNCA a senha pura, apenas o hash gerado pelo PasswordHasher.</summary>
    public string SenhaHash { get; set; } = string.Empty;

    /// <summary>Administrador da plataforma (o dono do SystemOne). Cria lojas e donos.</summary>
    public bool AdministradorPlataforma { get; set; }

    /// <summary>Desativado = não entra em nenhuma loja.</summary>
    public bool Ativo { get; set; } = true;

    public DateTime? UltimoAcesso { get; set; }

    public List<UsuarioLoja> Vinculos { get; set; } = [];
}
