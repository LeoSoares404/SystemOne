using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    SystemOneDbContext db,
    TokenService tokenService,
    IPasswordHasher<Usuario> passwordHasher,
    IWebHostEnvironment env) : ControllerBase
{
    /// <summary>Mensagem única pra qualquer falha: não revela se o e-mail existe.</summary>
    private const string MensagemFalha = "E-mail ou senha inválidos.";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(Program.PoliticaLogin)]
    public async Task<ActionResult<UsuarioLogadoResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        // No login ainda não existe loja logada, então o filtro global esconderia
        // todos os usuários. Aqui (e só aqui) ignoramos o filtro de propósito.
        var usuario = await db.Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email && !u.Excluido);

        if (usuario is null || !usuario.Ativo)
            return Unauthorized(new { mensagem = MensagemFalha });

        var resultado = passwordHasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha);
        if (resultado == PasswordVerificationResult.Failed)
            return Unauthorized(new { mensagem = MensagemFalha });

        var loja = await db.Lojas.FirstOrDefaultAsync(l => l.Id == usuario.LojaId);
        if (loja is null || !loja.Ativa)
            return Unauthorized(new { mensagem = "Acesso da loja suspenso. Entre em contato com o suporte." });

        // Se o algoritmo de hash foi atualizado, regrava a senha no formato novo.
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
            usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.Senha);

        usuario.UltimoAcesso = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (token, expiraEm) = tokenService.Gerar(usuario, request.Lembrar);

        // O token vai num cookie HttpOnly: o JavaScript da página não consegue lê-lo,
        // então um script malicioso não consegue roubar a sessão.
        Response.Cookies.Append(Program.CookieAuth, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Expires = request.Lembrar ? expiraEm : null, // sem "lembrar": some ao fechar o navegador
            Path = "/"
        });

        return Ok(new UsuarioLogadoResponse(
            usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil.ToString(), loja.Id, loja.NomeFantasia));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(Program.CookieAuth, new CookieOptions { Path = "/" });
        return NoContent();
    }

    /// <summary>Retorna quem está logado. O front usa pra saber se a sessão ainda vale.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UsuarioLogadoResponse>> Me()
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id))
            return Unauthorized();

        // Aqui o filtro global já está ativo: só encontra o usuário se for da loja do token.
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id && u.Ativo);
        if (usuario is null) return Unauthorized();

        var loja = await db.Lojas.FirstAsync(l => l.Id == usuario.LojaId);
        if (!loja.Ativa) return Unauthorized();

        return Ok(new UsuarioLogadoResponse(
            usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil.ToString(), loja.Id, loja.NomeFantasia));
    }
}
