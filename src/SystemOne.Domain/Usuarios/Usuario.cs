using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Usuarios;

/// <summary>
/// Quem FAZ LOGIN no sistema (dono e administrativo).
/// Não confundir com Funcionário: vendedor é funcionário, mas não acessa o sistema.
///
/// Decisão provisória: um usuário pertence a UMA loja.
/// (Pendente confirmar se um dono pode ter várias lojas com o mesmo login.)
/// </summary>
public class Usuario : EntidadeDaLoja
{
    public required string Nome { get; set; }

    /// <summary>Usado como login. Único no sistema todo (guardado em minúsculas).</summary>
    public required string Email { get; set; }

    /// <summary>NUNCA a senha pura, apenas o hash gerado pelo PasswordHasher.</summary>
    public string SenhaHash { get; set; } = string.Empty;

    public PerfilUsuario Perfil { get; set; }

    /// <summary>Opcional: liga o usuário a um funcionário, se ele também for um.</summary>
    public Guid? FuncionarioId { get; set; }

    public bool Ativo { get; set; } = true;
    public DateTime? UltimoAcesso { get; set; }
}
