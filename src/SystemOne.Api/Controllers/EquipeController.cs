using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Configurações › Usuários e perfis. O dono (ou quem tiver a permissão) cria os logins
/// da equipe, monta perfis e decide o que cada um vê e mexe.
/// </summary>
[ApiController]
[Route("api/equipe")]
[Permissao(Permissoes.ConfiguracoesUsuarios)]
public class EquipeController(SystemOneDbContext db, IPasswordHasher<Usuario> hasher, AcessoAtual acessoAtual) : ControllerBase
{
    // ===================== CATÁLOGO =====================

    [HttpGet("permissoes")]
    public IEnumerable<Permissoes.Item> Catalogo() => Permissoes.Catalogo;

    // ===================== PERFIS =====================

    public record PerfilResponse(Guid Id, string Nome, string? Descricao, List<string> Permissoes, int Usuarios);

    public class PerfilForm
    {
        [Required(ErrorMessage = "Dê um nome ao perfil.")]
        [MaxLength(60, ErrorMessage = "O nome do perfil pode ter no máximo 60 caracteres.")]
        public string Nome { get; set; } = "";

        [MaxLength(200)] public string? Descricao { get; set; }
        public List<string> Permissoes { get; set; } = [];
    }

    [HttpGet("perfis")]
    public async Task<List<PerfilResponse>> ListarPerfis()
    {
        var perfis = await db.Perfis.AsNoTracking().OrderBy(p => p.Nome).ToListAsync();
        var uso = await db.UsuarioLojas.Where(v => v.PerfilId != null)
            .GroupBy(v => v.PerfilId!.Value)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

        return perfis.Select(p => new PerfilResponse(p.Id, p.Nome, p.Descricao, p.Permissoes, uso.GetValueOrDefault(p.Id))).ToList();
    }

    [HttpPost("perfis")]
    public async Task<ActionResult<PerfilResponse>> CriarPerfil(PerfilForm form)
    {
        var perfil = new Perfil { Nome = form.Nome, Descricao = form.Descricao, Permissoes = form.Permissoes ?? [] };
        perfil.Normalizar();

        if (await db.Perfis.AnyAsync(p => p.Nome == perfil.Nome))
            return BadRequest(new { mensagem = $"Já existe um perfil chamado \"{perfil.Nome}\"." });

        db.Perfis.Add(perfil);
        await db.SaveChangesAsync();
        return new PerfilResponse(perfil.Id, perfil.Nome, perfil.Descricao, perfil.Permissoes, 0);
    }

    [HttpPut("perfis/{id:guid}")]
    public async Task<ActionResult<PerfilResponse>> EditarPerfil(Guid id, PerfilForm form)
    {
        var perfil = await db.Perfis.FirstOrDefaultAsync(p => p.Id == id);
        if (perfil is null) return NotFound();

        perfil.Nome = form.Nome;
        perfil.Descricao = form.Descricao;
        perfil.Permissoes = form.Permissoes ?? [];
        perfil.Normalizar();

        if (await db.Perfis.AnyAsync(p => p.Nome == perfil.Nome && p.Id != id))
            return BadRequest(new { mensagem = $"Já existe um perfil chamado \"{perfil.Nome}\"." });

        // Proteção: quem está editando não pode tirar de si mesmo o acesso a esta tela
        // (senão ninguém além do dono conseguiria desfazer).
        var acesso = (await acessoAtual.ObterAsync())!;
        var meuVinculo = await db.UsuarioLojas.FirstAsync(v => v.UsuarioId == acesso.UsuarioId);
        if (!meuVinculo.Dono && meuVinculo.PerfilId == id && !perfil.Permissoes.Contains(Permissoes.ConfiguracoesUsuarios))
            return BadRequest(new { mensagem = "Você não pode tirar do seu próprio perfil o acesso a Usuários e perfis." });

        await db.SaveChangesAsync();
        var usuarios = await db.UsuarioLojas.CountAsync(v => v.PerfilId == id);
        return new PerfilResponse(perfil.Id, perfil.Nome, perfil.Descricao, perfil.Permissoes, usuarios);
    }

    [HttpDelete("perfis/{id:guid}")]
    public async Task<IActionResult> ExcluirPerfil(Guid id)
    {
        var perfil = await db.Perfis.FirstOrDefaultAsync(p => p.Id == id);
        if (perfil is null) return NotFound();

        var emUso = await db.UsuarioLojas.CountAsync(v => v.PerfilId == id);
        if (emUso > 0)
            return Conflict(new { mensagem = $"Este perfil está em uso por {emUso} usuário(s). Troque o perfil deles antes de excluir." });

        db.Perfis.Remove(perfil);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== USUÁRIOS =====================

    public record UsuarioEquipeResponse(
        Guid Id, Guid UsuarioId, string Nome, string Email, bool Dono, Guid? PerfilId, string? PerfilNome,
        bool Ativo, DateTime? UltimoAcesso, bool SouEu, List<Guid> EmpresaIds);

    public class NovoUsuarioForm
    {
        [Required(ErrorMessage = "Informe o nome.")][MaxLength(150)] public string Nome { get; set; } = "";
        [Required(ErrorMessage = "Informe o e-mail.")][EmailAddress(ErrorMessage = "E-mail inválido.")][MaxLength(150)]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Defina uma senha.")] public string Senha { get; set; } = "";
        [Required(ErrorMessage = "Escolha o perfil.")] public Guid? PerfilId { get; set; }
        /// <summary>Empresas (CNPJ) que ele vê no financeiro. Vazio = todas.</summary>
        public List<Guid>? EmpresaIds { get; set; }
    }

    public class EditarUsuarioForm
    {
        [Required(ErrorMessage = "Informe o nome.")][MaxLength(150)] public string Nome { get; set; } = "";
        public Guid? PerfilId { get; set; }
        public bool Ativo { get; set; } = true;
        /// <summary>Empresas (CNPJ) que ele vê no financeiro. Vazio = todas.</summary>
        public List<Guid>? EmpresaIds { get; set; }
    }

    /// <summary>Só empresas da loja; marcar todas = sem restrição (vazio).</summary>
    private async Task<List<Guid>> EmpresasValidas(List<Guid>? ids)
    {
        if (ids is null || ids.Count == 0) return [];
        var daLoja = await db.Empresas.Where(e => e.Ativa).Select(e => e.Id).ToListAsync();
        var validas = ids.Where(daLoja.Contains).Distinct().ToList();
        return validas.Count == daLoja.Count ? [] : validas;
    }

    public record NovaSenhaForm([Required(ErrorMessage = "Defina a nova senha.")] string Senha);

    [HttpGet("usuarios")]
    public async Task<List<UsuarioEquipeResponse>> ListarUsuarios()
    {
        var eu = (await acessoAtual.ObterAsync())!.UsuarioId;
        var vinculos = await db.UsuarioLojas.AsNoTracking()
            .Include(v => v.Usuario)
            .Include(v => v.Perfil)
            .OrderByDescending(v => v.Dono).ThenBy(v => v.Usuario.Nome)
            .ToListAsync();

        return vinculos.Select(v => Resposta(v, eu)).ToList();
    }

    [HttpPost("usuarios")]
    public async Task<ActionResult<UsuarioEquipeResponse>> CriarUsuario(NovoUsuarioForm form)
    {
        var email = form.Email.Trim().ToLowerInvariant();

        var erroSenha = RegrasDeSenha.Validar(form.Senha);
        if (erroSenha is not null) return BadRequest(new { mensagem = erroSenha });

        var perfil = await db.Perfis.FirstOrDefaultAsync(p => p.Id == form.PerfilId);
        if (perfil is null) return BadRequest(new { mensagem = "Escolha um perfil válido." });

        // Por enquanto, um login = uma loja. (Duas lojas com o mesmo login: etapa separada.)
        if (await db.Usuarios.AnyAsync(u => u.Email == email))
            return BadRequest(new { mensagem = "Já existe um login com este e-mail." });

        var usuario = new Usuario { Nome = form.Nome.Trim(), Email = email };
        usuario.SenhaHash = hasher.HashPassword(usuario, form.Senha);
        db.Usuarios.Add(usuario);

        var vinculo = new UsuarioLoja
        {
            UsuarioId = usuario.Id, Usuario = usuario, PerfilId = perfil.Id, Perfil = perfil,
            EmpresaIds = await EmpresasValidas(form.EmpresaIds)
        };
        db.UsuarioLojas.Add(vinculo);
        await db.SaveChangesAsync();

        return Resposta(vinculo, (await acessoAtual.ObterAsync())!.UsuarioId);
    }

    [HttpPut("usuarios/{id:guid}")]
    public async Task<ActionResult<UsuarioEquipeResponse>> EditarUsuario(Guid id, EditarUsuarioForm form)
    {
        var vinculo = await db.UsuarioLojas.Include(v => v.Usuario).Include(v => v.Perfil).FirstOrDefaultAsync(v => v.Id == id);
        if (vinculo is null) return NotFound();

        var acesso = (await acessoAtual.ObterAsync())!;
        var souEu = vinculo.UsuarioId == acesso.UsuarioId;

        if (vinculo.Dono && !acesso.Dono)
            return StatusCode(403, new { mensagem = "Só o dono pode alterar o cadastro do dono." });

        if (souEu && !form.Ativo)
            return BadRequest(new { mensagem = "Você não pode desativar o seu próprio login." });

        if (!vinculo.Dono)
        {
            var perfil = await db.Perfis.FirstOrDefaultAsync(p => p.Id == form.PerfilId);
            if (perfil is null) return BadRequest(new { mensagem = "Escolha um perfil válido." });

            if (souEu && !perfil.Permissoes.Contains(Permissoes.ConfiguracoesUsuarios))
                return BadRequest(new { mensagem = "Você não pode trocar o seu próprio perfil por um sem acesso a Usuários e perfis." });

            vinculo.PerfilId = perfil.Id;
            vinculo.Perfil = perfil;
            vinculo.Ativo = form.Ativo;
            if (form.EmpresaIds is not null) vinculo.EmpresaIds = await EmpresasValidas(form.EmpresaIds);
        }

        vinculo.Usuario.Nome = form.Nome.Trim();
        await db.SaveChangesAsync();
        return Resposta(vinculo, acesso.UsuarioId);
    }

    /// <summary>Define uma nova senha para alguém da equipe (ex.: esqueceu a senha).</summary>
    [HttpPost("usuarios/{id:guid}/senha")]
    public async Task<IActionResult> RedefinirSenha(Guid id, NovaSenhaForm form)
    {
        var vinculo = await db.UsuarioLojas.Include(v => v.Usuario).FirstOrDefaultAsync(v => v.Id == id);
        if (vinculo is null) return NotFound();

        var acesso = (await acessoAtual.ObterAsync())!;
        if (vinculo.Dono && vinculo.UsuarioId != acesso.UsuarioId)
            return StatusCode(403, new { mensagem = "A senha do dono só pode ser trocada por ele mesmo." });

        var erro = RegrasDeSenha.Validar(form.Senha);
        if (erro is not null) return BadRequest(new { mensagem = erro });

        vinculo.Usuario.SenhaHash = hasher.HashPassword(vinculo.Usuario, form.Senha);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static UsuarioEquipeResponse Resposta(UsuarioLoja v, Guid eu) => new(
        v.Id, v.UsuarioId, v.Usuario.Nome, v.Usuario.Email, v.Dono, v.PerfilId,
        v.Dono ? "Dono" : v.Perfil?.Nome, v.Ativo && v.Usuario.Ativo, v.Usuario.UltimoAcesso, v.UsuarioId == eu,
        v.Dono ? [] : v.EmpresaIds);
}
