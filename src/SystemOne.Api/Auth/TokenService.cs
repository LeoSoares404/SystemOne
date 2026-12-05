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

    public (string Token, DateTime ExpiraEm) Gerar(Usuario usuario, bool lembrar)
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
            new(ClaimTypes.Role, usuario.Perfil.ToString()),
            new(LojaAtualDoUsuario.ClaimLojaId, usuario.LojaId.ToString()),
        };

        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Chave));
        var token = new JwtSecurityToken(
            issuer: _jwt.Emissor,
            audience: _jwt.Audiencia,
            claims: claims,
            expires: expiraEm,
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiraEm);
    }
}
