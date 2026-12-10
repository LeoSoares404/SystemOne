using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Configurações › Dados da loja › Empresas (CNPJ).
/// Uma loja pode ter mais de uma empresa: estoque junto, financeiro separado, contrato com o CNPJ do carro.
/// </summary>
[ApiController]
[Route("api/empresas")]
[Authorize]
public class EmpresasController(SystemOneDbContext db) : ControllerBase
{
    public class EmpresaForm
    {
        [Required(ErrorMessage = "Informe o nome da empresa.")][MaxLength(150)] public string Nome { get; set; } = "";
        [MaxLength(200)] public string? RazaoSocial { get; set; }
        public string? Cnpj { get; set; }
        [MaxLength(20)] public string? InscricaoEstadual { get; set; }
        [MaxLength(20)] public string? Telefone { get; set; }
        [MaxLength(150)][EmailAddress(ErrorMessage = "E-mail inválido.")] public string? Email { get; set; }
        public Endereco Endereco { get; set; } = new();
        public bool Ativa { get; set; } = true;
    }

    public record EmpresaResponse(Guid Id, string Nome, string? RazaoSocial, string? Cnpj, string? InscricaoEstadual,
        string? Telefone, string? Email, Endereco Endereco, bool Principal, bool Ativa, int VeiculosNoEstoque);

    /// <summary>Lista para os seletores (cadastro do carro, contas) e para a tela de configurações.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<EmpresaResponse>> Listar()
    {
        var empresas = await db.Empresas.AsNoTracking()
            .OrderByDescending(e => e.Principal).ThenBy(e => e.Nome).ToListAsync();
        var noEstoque = await db.Veiculos.AsNoTracking()
            .Where(v => v.EmpresaId != null && (v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado))
            .GroupBy(v => v.EmpresaId!.Value).Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);
        return empresas.Select(e => Resposta(e, noEstoque.GetValueOrDefault(e.Id))).ToList();
    }

    [HttpPost]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<EmpresaResponse>> Criar(EmpresaForm form)
    {
        var empresa = new Empresa { Nome = form.Nome.Trim() };
        var erro = await Aplicar(form, empresa);
        if (erro is not null) return BadRequest(new { mensagem = erro });
        db.Empresas.Add(empresa);
        await db.SaveChangesAsync();
        return Resposta(empresa, 0);
    }

    [HttpPut("{id:guid}")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<EmpresaResponse>> Editar(Guid id, EmpresaForm form)
    {
        var empresa = await db.Empresas.FirstOrDefaultAsync(e => e.Id == id);
        if (empresa is null) return NotFound();

        var noEstoque = await db.Veiculos.CountAsync(v => v.EmpresaId == id &&
            (v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado));
        if (!form.Ativa && empresa.Principal)
            return BadRequest(new { mensagem = "A empresa principal não pode ser desativada." });
        if (!form.Ativa && noEstoque > 0)
            return BadRequest(new { mensagem = $"Esta empresa ainda tem {noEstoque} carro(s) no estoque. Passe-os para outra empresa antes de desativar." });

        var erro = await Aplicar(form, empresa);
        if (erro is not null) return BadRequest(new { mensagem = erro });
        await db.SaveChangesAsync();
        return Resposta(empresa, noEstoque);
    }

    private async Task<string?> Aplicar(EmpresaForm form, Empresa e)
    {
        static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        var cnpj = DocumentoBr.SoDigitos(form.Cnpj);
        if (cnpj is not null && !DocumentoBr.CnpjValido(cnpj)) return "CNPJ inválido. Confira os números.";
        if (cnpj is not null && await db.Empresas.AnyAsync(x => x.Cnpj == cnpj && x.Id != e.Id))
            return "Já existe uma empresa com este CNPJ na loja.";
        if (await db.Empresas.AnyAsync(x => x.Nome == form.Nome.Trim() && x.Id != e.Id))
            return "Já existe uma empresa com este nome na loja.";

        e.Nome = form.Nome.Trim();
        e.RazaoSocial = L(form.RazaoSocial);
        e.Cnpj = cnpj;
        e.InscricaoEstadual = L(form.InscricaoEstadual);
        e.Telefone = DocumentoBr.SoDigitos(form.Telefone);
        e.Email = L(form.Email)?.ToLowerInvariant();
        e.Ativa = form.Ativa || e.Principal;
        var en = form.Endereco ?? new Endereco();
        e.Endereco.Cep = DocumentoBr.SoDigitos(en.Cep);
        e.Endereco.Logradouro = L(en.Logradouro);
        e.Endereco.Numero = L(en.Numero);
        e.Endereco.Complemento = L(en.Complemento);
        e.Endereco.Bairro = L(en.Bairro);
        e.Endereco.Cidade = L(en.Cidade);
        e.Endereco.Uf = L(en.Uf)?.ToUpperInvariant();
        return null;
    }

    private static EmpresaResponse Resposta(Empresa e, int noEstoque) => new(
        e.Id, e.Nome, e.RazaoSocial, e.Cnpj, e.InscricaoEstadual, e.Telefone, e.Email, e.Endereco, e.Principal, e.Ativa, noEstoque);
}
