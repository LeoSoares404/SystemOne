using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SystemOne.Api.Tenancy;
using SystemOne.Domain.Usuarios;

namespace SystemOne.Api.Auth;

/// <summary>Gera o JWT do usuário logado. É aqui que a loja entra no token.</summary>
public class TokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions _jwt = options.Value;

    public const string ClaimAdministrador = "adm_plataforma";

    /// <param name="lojaId">Loja em que a pessoa está entrando (null para o administrador da plataforma).</param>
    public (string Token, DateTime ExpiraEm) Gerar(Usuario usuario, Guid? lojaId, bool lembrar)
    {
        var expiraEm = lembrar
            ? DateTime.UtcNow.AddDays(_jwt.ValidadeLembrarDias)
            : DateTime.UtcNow.AddHours(_jwt.ValidadeHoras);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Email, usuario.Email),
        };

        // As PERMISSÕES não vão no token de propósito: são lidas do banco a cada requisição
        // (AcessoAtual), para que mudanças feitas pelo dono valham na hora.
        if (lojaId is not null)
            claims.Add(new Claim(LojaAtualDoUsuario.ClaimLojaId, lojaId.Value.ToString()));
        if (usuario.AdministradorPlataforma)
            claims.Add(new Claim(ClaimAdministrador, "true"));

        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Chave));
        var token = new JwtSecurityToken(
            issuer: _jwt.Emissor,
            audience: _jwt.Audiencia,
            claims: claims,
            expires: expiraEm,
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiraEm);
    }

    /// <summary>Regras de validação do token (usadas pelo middleware de autenticação e por LerPrincipal).</summary>
    public static TokenValidationParameters ParametrosValidacao(JwtOptions jwt) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Emissor,
        ValidateAudience = true,
        ValidAudience = jwt.Audiencia,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };

    /// <summary>Transforma um token recém-gerado em "usuário logado" (usado logo após o login).</summary>
    public ClaimsPrincipal LerPrincipal(string token)
    {
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        return handler.ValidateToken(token, ParametrosValidacao(_jwt), out _);
    }
}
