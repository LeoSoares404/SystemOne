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
    IReadOnlySet<string> Permissoes,
    IReadOnlyList<EmpresaAcesso> Empresas,
    Guid? EmpresaAtual)
{
    public bool Pode(string permissao) => Dono || Permissoes.Contains(permissao);

    /// <summary>Empresas que entram no financeiro agora: a escolhida no topo, ou todas as que o usuário pode ver ("As duas").</summary>
    public IReadOnlyList<Guid> EmpresasVisiveis =>
        EmpresaAtual is { } id ? [id] : Empresas.Select(e => e.Id).ToList();

    /// <summary>Pode ver/lançar nesta empresa?</summary>
    public bool VeEmpresa(Guid? empresaId) => empresaId is { } id && Empresas.Any(e => e.Id == id);

    /// <summary>Empresa onde cai um lançamento novo sem empresa escolhida: a do topo, ou a principal permitida.</summary>
    public Guid? EmpresaParaLancar =>
        EmpresaAtual ?? Empresas.FirstOrDefault(e => e.Principal)?.Id ?? Empresas.FirstOrDefault()?.Id;
}

/// <summary>Uma empresa (CNPJ) da loja que o usuário pode ver.</summary>
public record EmpresaAcesso(Guid Id, string Nome, bool Principal);

/// <summary>
/// Carrega o acesso do usuário logado DIRETO DO BANCO (uma vez por requisição).
/// Por isso, se o dono tirar uma permissão ou desativar um login, vale na hora,
/// sem esperar o token expirar.
/// </summary>
public class AcessoAtual(IHttpContextAccessor http, SystemOneDbContext db)
{
    /// <summary>O front manda a empresa escolhida no seletor do topo neste cabeçalho (id ou "todas").</summary>
    public const string CabecalhoEmpresa = "X-Empresa";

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
            return _acesso = new Acesso(usuario.Id, usuario.Nome, usuario.Email, true, null, null, false, null, vazio, [], null);

        if (!Guid.TryParse(usuarioClaim.FindFirst(LojaAtualDoUsuario.ClaimLojaId)?.Value, out var lojaId)) return null;

        // O filtro global já limita à loja do token; conferimos vínculo e loja ativos.
        var vinculo = await db.UsuarioLojas.AsNoTracking()
            .Include(v => v.Perfil)
            .FirstOrDefaultAsync(v => v.UsuarioId == usuarioId && v.Ativo);
        if (vinculo is null) return null;

        var loja = await db.Lojas.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lojaId && l.Ativa);
        if (loja is null) return null;

        // Empresas (CNPJ) que o usuário vê. Dono e vínculo sem restrição: todas as ativas.
        var empresas = await db.Empresas.AsNoTracking().Where(e => e.Ativa)
            .OrderByDescending(e => e.Principal).ThenBy(e => e.Nome)
            .Select(e => new EmpresaAcesso(e.Id, e.Nome, e.Principal)).ToListAsync();
        if (!vinculo.Dono && vinculo.EmpresaIds.Count > 0)
            empresas = empresas.Where(e => vinculo.EmpresaIds.Contains(e.Id)).ToList();

        // Empresa escolhida no topo (cabeçalho X-Empresa). "todas" ou vazio = todas as permitidas.
        // Com uma empresa só, ela é sempre a atual.
        Guid? atual = null;
        var pedida = http.HttpContext?.Request.Headers[CabecalhoEmpresa].ToString();
        if (Guid.TryParse(pedida, out var idPedido) && empresas.Any(e => e.Id == idPedido)) atual = idPedido;
        if (empresas.Count == 1) atual = empresas[0].Id;

        return _acesso = new Acesso(
            usuario.Id, usuario.Nome, usuario.Email, false, loja.Id, loja.NomeFantasia,
            vinculo.Dono, vinculo.Dono ? "Dono" : vinculo.Perfil?.Nome,
            vinculo.PermissoesEfetivas().ToHashSet(), empresas, atual);
    }

    public async Task<bool> PodeAsync(string permissao) => (await ObterAsync())?.Pode(permissao) == true;
}
