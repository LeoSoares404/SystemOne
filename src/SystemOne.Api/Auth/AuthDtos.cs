using System.ComponentModel.DataAnnotations;

namespace SystemOne.Api.Auth;

public record LoginRequest(
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    string Email,

    [Required(ErrorMessage = "Informe a senha.")]
    string Senha,

    bool Lembrar = false);

public record UsuarioLogadoResponse(
    Guid Id,
    string Nome,
    string Email,
    string Perfil,
    Guid LojaId,
    string LojaNome);
