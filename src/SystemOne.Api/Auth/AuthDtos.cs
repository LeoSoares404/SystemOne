using System.ComponentModel.DataAnnotations;

namespace SystemOne.Api.Auth;

public record LoginRequest(
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    string Email,

    [Required(ErrorMessage = "Informe a senha.")]
    string Senha,

    bool Lembrar = false);

/// <summary>Quem está logado e o que pode fazer. O front usa para montar menu e esconder o que não pode.</summary>
public record UsuarioLogadoResponse(
    Guid Id,
    string Nome,
    string Email,
    bool AdministradorPlataforma,
    Guid? LojaId,
    string? LojaNome,
    bool Dono,
    string? Perfil,
    IEnumerable<string> Permissoes,
    IReadOnlyList<EmpresaAcesso> Empresas,
    Guid? EmpresaAtual)
{
    public static UsuarioLogadoResponse De(Acesso a) => new(
        a.UsuarioId, a.Nome, a.Email, a.AdministradorPlataforma, a.LojaId, a.LojaNome, a.Dono, a.PerfilNome,
        a.Dono ? Domain.Usuarios.Permissoes.Todas : a.Permissoes.OrderBy(p => p), a.Empresas, a.EmpresaAtual);
}

public record TrocarSenhaRequest(
    [Required(ErrorMessage = "Informe a senha atual.")] string SenhaAtual,
    [Required(ErrorMessage = "Informe a nova senha.")] string NovaSenha);
