using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Lojas;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Lojas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Área do administrador da plataforma (o dono do SystemOne): cria lojas e donos, bloqueia e libera.
/// Aqui os filtros de loja são ignorados de propósito, porque o administrador enxerga todas as lojas.
/// </summary>
[ApiController]
[Authorize]
[AdministradorPlataforma]
[Route("api/admin")]
public class AdminController(SystemOneDbContext db, CriacaoDeLoja criacao) : ControllerBase
{
    public record LojaResumo(
        Guid Id, string NomeFantasia, string? RazaoSocial, string? Cnpj, string? Cidade, string? Uf,
        bool Ativa, DateTime CriadoEm, string? DonoNome, string? DonoEmail, int Usuarios, int Cnpjs, decimal Mensalidades, DateTime? UltimoAcesso);

    public class NovaLojaForm
    {
        [Required(ErrorMessage = "Informe o nome fantasia.")][MaxLength(150)] public string NomeFantasia { get; set; } = "";
        [MaxLength(200)] public string? RazaoSocial { get; set; }
        public string? Cnpj { get; set; }
        [MaxLength(20)] public string? Telefone { get; set; }
        [MaxLength(150)][EmailAddress(ErrorMessage = "E-mail da loja inválido.")] public string? Email { get; set; }
        [MaxLength(100)] public string? Cidade { get; set; }
        [MaxLength(2)] public string? Uf { get; set; }

        [Required(ErrorMessage = "Informe o nome do dono.")][MaxLength(150)] public string DonoNome { get; set; } = "";
        [Required(ErrorMessage = "Informe o e-mail do dono.")][EmailAddress(ErrorMessage = "E-mail do dono inválido.")]
        public string DonoEmail { get; set; } = "";
        [Required(ErrorMessage = "Defina a senha inicial do dono.")] public string DonoSenha { get; set; } = "";
    }

    public record SituacaoForm(bool Ativa);

    [HttpGet("lojas")]
    public async Task<List<LojaResumo>> ListarLojas()
    {
        var lojas = await db.Lojas.AsNoTracking().OrderBy(l => l.NomeFantasia).ToListAsync();

        var vinculos = await db.UsuarioLojas.IgnoreQueryFilters().AsNoTracking()
            .Where(v => !v.Excluido)
            .Select(v => new { v.LojaId, v.Dono, v.Usuario.Nome, v.Usuario.Email, v.Usuario.UltimoAcesso })
            .ToListAsync();

        // Empresas (CNPJs) de cada cliente e quanto somam de mensalidade
        var empresas = await db.Empresas.IgnoreQueryFilters()
            .Where(e => !e.Excluido && e.Ativa)
            .GroupBy(e => e.LojaId)
            .Select(g => new { g.Key, Total = g.Count(), Mensalidades = g.Sum(e => e.Mensalidade) })
            .ToDictionaryAsync(x => x.Key);

        return lojas.Select(l =>
        {
            var daLoja = vinculos.Where(v => v.LojaId == l.Id).ToList();
            var dono = daLoja.FirstOrDefault(v => v.Dono);
            return new LojaResumo(
                l.Id, l.NomeFantasia, l.RazaoSocial, l.Cnpj, l.Endereco.Cidade, l.Endereco.Uf, l.Ativa, l.CriadoEm,
                dono?.Nome, dono?.Email, daLoja.Count,
                empresas.TryGetValue(l.Id, out var e) ? e.Total : 0, empresas.TryGetValue(l.Id, out var e2) ? e2.Mensalidades : 0,
                daLoja.Max(v => v.UltimoAcesso));
        }).ToList();
    }

    [HttpPost("lojas")]
    public async Task<IActionResult> CriarLoja(NovaLojaForm form)
    {
        var cnpj = DocumentoBr.SoDigitos(form.Cnpj);
        if (cnpj is not null && !DocumentoBr.CnpjValido(cnpj))
            return BadRequest(new { mensagem = "CNPJ inválido." });

        var loja = new Loja
        {
            NomeFantasia = form.NomeFantasia.Trim(),
            RazaoSocial = string.IsNullOrWhiteSpace(form.RazaoSocial) ? null : form.RazaoSocial.Trim(),
            Cnpj = cnpj,
            Telefone = DocumentoBr.SoDigitos(form.Telefone),
            Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim().ToLowerInvariant(),
        };
        loja.Endereco.Cidade = string.IsNullOrWhiteSpace(form.Cidade) ? null : form.Cidade.Trim();
        loja.Endereco.Uf = string.IsNullOrWhiteSpace(form.Uf) ? null : form.Uf.Trim().ToUpperInvariant();

        var resultado = await criacao.CriarAsync(loja,
            new CriacaoDeLoja.DadosDono(form.DonoNome, form.DonoEmail, form.DonoSenha));

        return resultado.Erro is null
            ? Ok(new { id = loja.Id, mensagem = $"Loja \"{loja.NomeFantasia}\" criada. O dono já pode entrar com {form.DonoEmail.Trim().ToLowerInvariant()}." })
            : BadRequest(new { mensagem = resultado.Erro });
    }

    /// <summary>Bloqueia ou libera a loja inteira (ex.: falta de pagamento). Bloqueada: ninguém dela entra.</summary>
    [HttpPut("lojas/{id:guid}/situacao")]
    public async Task<IActionResult> AlterarSituacao(Guid id, SituacaoForm form)
    {
        var loja = await db.Lojas.FirstOrDefaultAsync(l => l.Id == id);
        if (loja is null) return NotFound();
        loja.Ativa = form.Ativa;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
