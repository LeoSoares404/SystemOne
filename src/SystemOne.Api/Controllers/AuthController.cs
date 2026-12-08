using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    SystemOneDbContext db,
    TokenService tokenService,
    IPasswordHasher<Usuario> passwordHasher,
    AcessoAtual acessoAtual,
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
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario is null || !usuario.Ativo)
            return Unauthorized(new { mensagem = MensagemFalha });

        var resultado = passwordHasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha);
        if (resultado == PasswordVerificationResult.Failed)
            return Unauthorized(new { mensagem = MensagemFalha });

        Guid? lojaId = null;
        if (!usuario.AdministradorPlataforma)
        {
            // Ainda sem loja logada: ignoramos o filtro de loja de propósito, só aqui.
            var lojasAtivas = db.Lojas.Where(l => l.Ativa).Select(l => l.Id);
            var vinculo = await db.UsuarioLojas
                .IgnoreQueryFilters()
                .Where(v => v.UsuarioId == usuario.Id && v.Ativo && !v.Excluido && lojasAtivas.Contains(v.LojaId))
                .OrderBy(v => v.CriadoEm) // TODO (duas lojas do Alex): deixar a pessoa escolher a loja
                .FirstOrDefaultAsync();

            if (vinculo is null)
                return Unauthorized(new { mensagem = "Seu login não tem acesso liberado a nenhuma loja. Fale com o dono da loja." });

            lojaId = vinculo.LojaId;
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
            usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.Senha);
        usuario.UltimoAcesso = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (token, expiraEm) = tokenService.Gerar(usuario, lojaId, request.Lembrar);
        GravarCookie(token, request.Lembrar ? expiraEm : null);

        // Monta a resposta igual à do /me (com as permissões), usando o token que acabou de ser criado.
        HttpContext.User = tokenService.LerPrincipal(token);
        var acesso = await acessoAtual.ObterAsync();
        return acesso is null ? Unauthorized(new { mensagem = MensagemFalha }) : UsuarioLogadoResponse.De(acesso);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(Program.CookieAuth, new CookieOptions { Path = "/" });
        return NoContent();
    }

    /// <summary>Quem está logado e o que pode fazer. O front usa pra montar o menu.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UsuarioLogadoResponse>> Me()
    {
        var acesso = await acessoAtual.ObterAsync();
        return acesso is null ? Unauthorized() : UsuarioLogadoResponse.De(acesso);
    }

    /// <summary>A própria pessoa troca a senha.</summary>
    [HttpPost("senha")]
    [Authorize]
    public async Task<IActionResult> TrocarSenha(TrocarSenhaRequest request)
    {
        var acesso = await acessoAtual.ObterAsync();
        if (acesso is null) return Unauthorized();

        var usuario = await db.Usuarios.FirstAsync(u => u.Id == acesso.UsuarioId);
        if (passwordHasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.SenhaAtual) == PasswordVerificationResult.Failed)
            return BadRequest(new { mensagem = "A senha atual está incorreta." });

        var erro = RegrasDeSenha.Validar(request.NovaSenha);
        if (erro is not null) return BadRequest(new { mensagem = erro });

        usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.NovaSenha);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private void GravarCookie(string token, DateTime? expira)
    {
        // Token em cookie HttpOnly: o JavaScript da página não consegue lê-lo (proteção contra XSS).
        Response.Cookies.Append(Program.CookieAuth, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Expires = expira, // sem "lembrar": some ao fechar o navegador
            Path = "/"
        });
    }
}
