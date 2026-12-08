using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Tenancy;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Auth;

/// <summary>Quem está usando o sistema agora, em qual loja e o que pode fazer.</summary>
public record Acesso(
    Guid UsuarioId,
    string Nome,
    string Email,
    bool AdministradorPlataforma,
    Guid? LojaId,
    string? LojaNome,
    bool Dono,
    string? PerfilNome,
    IReadOnlySet<string> Permissoes)
{
    public bool Pode(string permissao) => Dono || Permissoes.Contains(permissao);
}

/// <summary>
/// Carrega o acesso do usuário logado DIRETO DO BANCO (uma vez por requisição).
/// Por isso, se o dono tirar uma permissão ou desativar um login, vale na hora,
/// sem esperar o token expirar.
/// </summary>
public class AcessoAtual(IHttpContextAccessor http, SystemOneDbContext db)
{
    private Acesso? _acesso;
    private bool _carregado;

    public async Task<Acesso?> ObterAsync()
    {
        if (_carregado) return _acesso;
        _carregado = true;

        var usuarioClaim = http.HttpContext?.User;
        if (usuarioClaim?.Identity?.IsAuthenticated != true) return null;
        if (!Guid.TryParse(usuarioClaim.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId)) return null;

        var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId && u.Ativo);
        if (usuario is null) return null;

        var vazio = new HashSet<string>();

        // Administrador da plataforma: não entra em loja nenhuma por este caminho.
        if (usuario.AdministradorPlataforma)
            return _acesso = new Acesso(usuario.Id, usuario.Nome, usuario.Email, true, null, null, false, null, vazio);

        if (!Guid.TryParse(usuarioClaim.FindFirst(LojaAtualDoUsuario.ClaimLojaId)?.Value, out var lojaId)) return null;

        // O filtro global já limita à loja do token; conferimos vínculo e loja ativos.
        var vinculo = await db.UsuarioLojas.AsNoTracking()
            .Include(v => v.Perfil)
            .FirstOrDefaultAsync(v => v.UsuarioId == usuarioId && v.Ativo);
        if (vinculo is null) return null;

        var loja = await db.Lojas.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lojaId && l.Ativa);
        if (loja is null) return null;

        return _acesso = new Acesso(
            usuario.Id, usuario.Nome, usuario.Email, false, loja.Id, loja.NomeFantasia,
            vinculo.Dono, vinculo.Dono ? "Dono" : vinculo.Perfil?.Nome,
            vinculo.PermissoesEfetivas().ToHashSet());
    }

    public async Task<bool> PodeAsync(string permissao) => (await ObterAsync())?.Pode(permissao) == true;
}
