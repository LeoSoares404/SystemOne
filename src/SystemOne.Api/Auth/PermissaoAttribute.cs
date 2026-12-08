using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SystemOne.Domain.Usuarios;

namespace SystemOne.Api.Auth;

/// <summary>
/// Exige uma permissão para acessar a ação. Uso:
///   [Permissao(Permissoes.EstoqueEditar)]
/// Sem login ou sem vínculo ativo com a loja → 401. Sem a permissão → 403 com mensagem clara.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public class PermissaoAttribute(string permissao) : TypeFilterAttribute(typeof(PermissaoFiltro))
{
    public string Permissao { get; } = permissao;
}

public class PermissaoFiltro(AcessoAtual acessoAtual) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        // Pode haver mais de um [Permissao] (controller + ação): todos precisam passar.
        var exigidas = contexto.ActionDescriptor.EndpointMetadata
            .OfType<PermissaoAttribute>()
            .Select(p => p.Permissao)
            .Distinct();

        var acesso = await acessoAtual.ObterAsync();
        if (acesso is null || acesso.LojaId is null)
        {
            contexto.Result = new UnauthorizedObjectResult(new { mensagem = "Sua sessão expirou ou seu acesso foi alterado. Entre novamente." });
            return;
        }

        var faltando = exigidas.FirstOrDefault(p => !acesso.Pode(p));
        if (faltando is not null)
        {
            var nome = Permissoes.Catalogo.FirstOrDefault(c => c.Codigo == faltando);
            var texto = nome is null ? faltando : $"{nome.Modulo} › {nome.Nome}";
            contexto.Result = new ObjectResult(new { mensagem = $"Você não tem permissão para isso ({texto}). Fale com o dono da loja." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}

/// <summary>Só o administrador da plataforma (o dono do SystemOne).</summary>
public class AdministradorPlataformaAttribute() : TypeFilterAttribute(typeof(AdministradorPlataformaFiltro));

public class AdministradorPlataformaFiltro(AcessoAtual acessoAtual) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var acesso = await acessoAtual.ObterAsync();
        if (acesso is null)
            contexto.Result = new UnauthorizedResult();
        else if (!acesso.AdministradorPlataforma)
            contexto.Result = new ObjectResult(new { mensagem = "Área restrita ao administrador do SystemOne." }) { StatusCode = 403 };
    }
}
