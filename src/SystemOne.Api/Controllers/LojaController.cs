using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using SystemOne.Api.Arquivos;
using SystemOne.Api.Auth;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>Configurações › Dados da loja: o que aparece nos contratos (razão social, CNPJ, endereço, logo).</summary>
[ApiController]
[Route("api/loja")]
public class LojaController(SystemOneDbContext db, ArquivoService arquivos, AcessoAtual acesso) : ControllerBase
{
    public class LojaForm
    {
        [Required(ErrorMessage = "Informe o nome fantasia.")][MaxLength(150)] public string NomeFantasia { get; set; } = "";
        [MaxLength(200)] public string? RazaoSocial { get; set; }
        public string? Cnpj { get; set; }
        [MaxLength(20)] public string? InscricaoEstadual { get; set; }
        [MaxLength(20)] public string? Telefone { get; set; }
        [MaxLength(150)][EmailAddress(ErrorMessage = "E-mail inválido.")] public string? Email { get; set; }
        public Endereco Endereco { get; set; } = new();
        [Range(0, 100, ErrorMessage = "A margem vai de 0% a 100%.")] public decimal MargemDesejadaPercentual { get; set; } = 15m;
    }

    public class LojaResponse : LojaForm
    {
        public Guid Id { get; set; }
        public bool TemLogo { get; set; }
    }

    private async Task<Domain.Lojas.Loja> LojaAtual()
    {
        var lojaId = (await acesso.ObterAsync())!.LojaId!.Value;
        return await db.Lojas.FirstAsync(l => l.Id == lojaId);
    }

    private static LojaResponse Resposta(Domain.Lojas.Loja l) => new()
    {
        Id = l.Id,
        NomeFantasia = l.NomeFantasia,
        RazaoSocial = l.RazaoSocial,
        Cnpj = l.Cnpj,
        InscricaoEstadual = l.InscricaoEstadual,
        Telefone = l.Telefone,
        Email = l.Email,
        Endereco = l.Endereco,
        MargemDesejadaPercentual = l.MargemDesejadaPercentual,
        TemLogo = l.LogoArquivoId is not null
    };

    [HttpGet]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<LojaResponse> Obter() => Resposta(await LojaAtual());

    [HttpPut]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<LojaResponse>> Salvar(LojaForm form)
    {
        static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        var cnpj = DocumentoBr.SoDigitos(form.Cnpj);
        if (cnpj is not null && !DocumentoBr.CnpjValido(cnpj))
            return BadRequest(new { mensagem = "CNPJ inválido. Confira os números." });

        var loja = await LojaAtual();
        if (cnpj is not null && await db.Lojas.AnyAsync(l => l.Cnpj == cnpj && l.Id != loja.Id))
            return BadRequest(new { mensagem = "Este CNPJ já está cadastrado em outra loja do sistema." });

        loja.NomeFantasia = form.NomeFantasia.Trim();
        loja.RazaoSocial = L(form.RazaoSocial);
        loja.Cnpj = cnpj;
        loja.InscricaoEstadual = L(form.InscricaoEstadual);
        loja.Telefone = DocumentoBr.SoDigitos(form.Telefone);
        loja.Email = L(form.Email)?.ToLowerInvariant();
        loja.MargemDesejadaPercentual = Math.Round(form.MargemDesejadaPercentual, 2);
        var e = form.Endereco ?? new Endereco();
        loja.Endereco.Cep = DocumentoBr.SoDigitos(e.Cep);
        loja.Endereco.Logradouro = L(e.Logradouro);
        loja.Endereco.Numero = L(e.Numero);
        loja.Endereco.Complemento = L(e.Complemento);
        loja.Endereco.Bairro = L(e.Bairro);
        loja.Endereco.Cidade = L(e.Cidade);
        loja.Endereco.Uf = L(e.Uf)?.ToUpperInvariant();

        await db.SaveChangesAsync();
        return Resposta(loja);
    }

    /// <summary>Envia a logo (JPG, PNG ou WEBP). Substitui a anterior.</summary>
    [HttpPost("logo")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<LojaResponse>> EnviarLogo(IFormFile arquivo)
    {
        var resultado = await arquivos.ReceberAsync(arquivo, User);
        if (resultado.Erro is not null) return BadRequest(new { mensagem = resultado.Erro });
        if (!resultado.Arquivo!.TipoConteudo.StartsWith("image/"))
        {
            db.Arquivos.Remove(resultado.Arquivo); // ainda não foi salvo: só descarta
            return BadRequest(new { mensagem = "A logo precisa ser uma imagem (JPG, PNG ou WEBP)." });
        }

        var loja = await LojaAtual();
        loja.LogoArquivoId = resultado.Arquivo.Id;
        await db.SaveChangesAsync();
        return Resposta(loja);
    }

    [HttpDelete("logo")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<LojaResponse>> RemoverLogo()
    {
        var loja = await LojaAtual();
        loja.LogoArquivoId = null;
        await db.SaveChangesAsync();
        return Resposta(loja);
    }

    /// <summary>A logo, para qualquer pessoa da loja (aparece nos contratos).</summary>
    [HttpGet("logo")]
    [Authorize]
    public async Task<IActionResult> Logo()
    {
        var a = await acesso.ObterAsync();
        if (a?.LojaId is null) return Unauthorized();

        var loja = await db.Lojas.AsNoTracking().FirstAsync(l => l.Id == a.LojaId);
        if (loja.LogoArquivoId is null) return NotFound();

        var arquivo = await db.Arquivos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == loja.LogoArquivoId);
        if (arquivo is null) return NotFound();

        var conteudo = await arquivos.AbrirAsync(arquivo);
        if (conteudo is null) return NotFound();

        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.CacheControl] = "private, no-cache";
        return File(conteudo, arquivo.TipoConteudo);
    }
}
