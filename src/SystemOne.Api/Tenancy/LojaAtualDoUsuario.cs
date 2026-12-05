using SystemOne.Infrastructure.Tenancy;

namespace SystemOne.Api.Tenancy;

/// <summary>
/// Descobre a loja da requisição lendo o token (JWT) do usuário logado.
/// O login (próxima etapa) vai gravar a claim "loja_id" dentro do token.
/// </summary>
public class LojaAtualDoUsuario(IHttpContextAccessor httpContextAccessor) : ILojaAtual
{
    public const string ClaimLojaId = "loja_id";

    public Guid? LojaId
    {
        get
        {
            var valor = httpContextAccessor.HttpContext?.User.FindFirst(ClaimLojaId)?.Value;
            return Guid.TryParse(valor, out var id) ? id : null;
        }
    }
}
