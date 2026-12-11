using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Domain.Assinaturas;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Admin da plataforma: visão geral de todas as lojas e o detalhe de cada uma (dados, plano, empresas, usuários).
/// Ignora os filtros de loja de propósito (o admin vê todas). Nada aqui aparece para as lojas.
/// </summary>
[ApiController]
[Authorize]
[AdministradorPlataforma]
[Route("api/admin")]
public class AdminPainelController(SystemOneDbContext db, IPasswordHasher<Usuario> hasher) : ControllerBase
{
    private ObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    // ===================== VISÃO GERAL =====================

    public record LojaNaVisao(Guid Id, string Nome, bool Ativa, string? Cidade, string? Uf, string? Dono,
        int Usuarios, DateTime? UltimoAcesso, int NoPatio, int VendasMes, decimal ValorVendasMes,
        int ConsultasMes, decimal CustoConsultasMes, decimal Mensalidade,
        string? FaturaMes, decimal EmAtraso, int DiasAtraso);

    public record VisaoGeral(DateOnly Competencia, int LojasAtivas, int LojasInativas, decimal ReceitaMensal,
        decimal ReceberMes, decimal RecebidoMes, decimal EmAtraso, int LojasEmAtraso,
        int ConsultasMes, decimal CustoConsultasMes, int SemAcesso7Dias, List<LojaNaVisao> Lojas);

    [HttpGet("visao-geral")]
    public async Task<VisaoGeral> Visao()
    {
        var hoje = Relogio.Hoje();
        var competencia = Cobranca.Competencia(hoje);
        var inicioUtc = Relogio.InicioDoDiaUtc(competencia);
        var fimUtc = Relogio.InicioDoDiaUtc(competencia.AddMonths(1));

        var lojas = await db.Lojas.AsNoTracking().OrderBy(l => l.NomeFantasia).ToListAsync();
        var vinculos = await db.UsuarioLojas.IgnoreQueryFilters().AsNoTracking().Where(v => !v.Excluido)
            .Select(v => new { v.LojaId, v.Dono, v.Ativo, v.Usuario.Nome, v.Usuario.UltimoAcesso }).ToListAsync();
        var patio = await db.Veiculos.IgnoreQueryFilters().Where(v => !v.Excluido &&
                (v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado))
            .GroupBy(v => v.LojaId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var vendas = await db.Vendas.IgnoreQueryFilters().Where(v => !v.Excluido && v.Status == StatusVenda.Concluida &&
                v.DataConclusao >= competencia && v.DataConclusao < competencia.AddMonths(1))
            .GroupBy(v => v.LojaId).Select(g => new { g.Key, N = g.Count(), Valor = g.Sum(v => v.ValorVenda) })
            .ToDictionaryAsync(x => x.Key);
        var consultas = await db.ConsultasPlaca.IgnoreQueryFilters().Where(c => !c.Excluido &&
                c.ConsultadaEm >= inicioUtc && c.ConsultadaEm < fimUtc)
            .GroupBy(c => c.LojaId).Select(g => new { g.Key, N = g.Count(), Custo = g.Sum(c => c.Preco ?? 0) })
            .ToDictionaryAsync(x => x.Key);
        var faturas = await db.FaturasLojas.AsNoTracking()
            .Where(f => f.Status != StatusFatura.Cancelada && (f.Competencia == competencia || f.Status == StatusFatura.Aberta))
            .ToListAsync();

        var linhas = lojas.Select(l =>
        {
            var vs = vinculos.Where(v => v.LojaId == l.Id).ToList();
            var doMes = faturas.FirstOrDefault(f => f.LojaId == l.Id && f.Competencia == competencia);
            var atrasadas = faturas.Where(f => f.LojaId == l.Id && f.Vencida(hoje)).ToList();
            return new LojaNaVisao(l.Id, l.NomeFantasia, l.Ativa, l.Endereco.Cidade, l.Endereco.Uf,
                vs.FirstOrDefault(v => v.Dono)?.Nome, vs.Count(v => v.Ativo), vs.Max(v => v.UltimoAcesso),
                patio.GetValueOrDefault(l.Id),
                vendas.TryGetValue(l.Id, out var vd) ? vd.N : 0, vendas.TryGetValue(l.Id, out var vd2) ? vd2.Valor : 0,
                consultas.TryGetValue(l.Id, out var c) ? c.N : 0, consultas.TryGetValue(l.Id, out var c2) ? c2.Custo : 0,
                l.Mensalidade,
                doMes is null ? null : doMes.Vencida(hoje) ? "Atrasada" : doMes.Status.ToString(),
                atrasadas.Sum(f => f.Total), atrasadas.Count == 0 ? 0 : atrasadas.Max(f => f.DiasAtraso(hoje)));
        }).ToList();

        var doMesTodas = faturas.Where(f => f.Competencia == competencia).ToList();
        var semanaAtras = DateTime.UtcNow.AddDays(-7);
        return new VisaoGeral(competencia,
            lojas.Count(l => l.Ativa), lojas.Count(l => !l.Ativa),
            lojas.Where(l => l.Ativa).Sum(l => l.Mensalidade),
            doMesTodas.Where(f => f.Status == StatusFatura.Aberta).Sum(f => f.Total),
            doMesTodas.Where(f => f.Status == StatusFatura.Paga).Sum(f => f.Total),
            linhas.Sum(l => l.EmAtraso), linhas.Count(l => l.EmAtraso > 0),
            linhas.Sum(l => l.ConsultasMes), linhas.Sum(l => l.CustoConsultasMes),
            linhas.Count(l => l.Ativa && (l.UltimoAcesso is null || l.UltimoAcesso < semanaAtras)),
            linhas);
    }

    // ===================== DETALHE DA LOJA =====================

    public record UsuarioDaLoja(Guid Id, string Nome, string Email, bool Dono, string? Perfil, bool Ativo, DateTime? UltimoAcesso);
    public record EmpresaDaLoja(Guid Id, string Nome, string? RazaoSocial, string? Cnpj, string? Cidade, string? Uf,
        bool Principal, bool Ativa, int NoPatio);
    public record PlanoLoja(decimal Mensalidade, int DiaVencimento, DateOnly? CobrancaDesde, decimal PrecoConsultaPlaca, string? Observacao);
    public record NumerosLoja(int NoPatio, int VendidosTotal, int VendasMes, decimal ValorVendasMes, int Clientes, int ConsultasMes);
    public record DetalheLoja(Guid Id, string NomeFantasia, string? Telefone, string? Email, bool Ativa, DateTime CriadoEm,
        PlanoLoja Plano, NumerosLoja Numeros, List<EmpresaDaLoja> Empresas, List<UsuarioDaLoja> Usuarios,
        List<AdminCobrancaController.FaturaResumo> Faturas);

    [HttpGet("lojas/{id:guid}")]
    public async Task<ActionResult<DetalheLoja>> Detalhe(Guid id)
    {
        var loja = await db.Lojas.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (loja is null) return NotFound();
        var hoje = Relogio.Hoje();
        var competencia = Cobranca.Competencia(hoje);
        var inicioUtc = Relogio.InicioDoDiaUtc(competencia);

        var veiculos = db.Veiculos.IgnoreQueryFilters().Where(v => v.LojaId == id && !v.Excluido);
        var noPatio = await veiculos.Where(v => v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado)
            .GroupBy(v => v.EmpresaId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        var vendasMes = await db.Vendas.IgnoreQueryFilters().Where(v => v.LojaId == id && !v.Excluido &&
                v.Status == StatusVenda.Concluida && v.DataConclusao >= competencia)
            .Select(v => v.ValorVenda).ToListAsync();

        var numeros = new NumerosLoja(
            noPatio.Sum(x => x.N),
            await veiculos.CountAsync(v => v.Status == StatusVeiculo.Vendido),
            vendasMes.Count, vendasMes.Sum(),
            await db.Clientes.IgnoreQueryFilters().CountAsync(c => c.LojaId == id && !c.Excluido),
            await db.ConsultasPlaca.IgnoreQueryFilters().CountAsync(c => c.LojaId == id && !c.Excluido && c.ConsultadaEm >= inicioUtc));

        var empresas = (await db.Empresas.IgnoreQueryFilters().AsNoTracking().Where(e => e.LojaId == id && !e.Excluido)
                .OrderByDescending(e => e.Principal).ThenBy(e => e.Nome).ToListAsync())
            .Select(e => new EmpresaDaLoja(e.Id, e.Nome, e.RazaoSocial, e.Cnpj, e.Endereco.Cidade, e.Endereco.Uf,
                e.Principal, e.Ativa, noPatio.FirstOrDefault(x => x.Key == e.Id)?.N ?? 0)).ToList();

        var usuarios = await db.UsuarioLojas.IgnoreQueryFilters().AsNoTracking().Where(v => v.LojaId == id && !v.Excluido)
            .OrderByDescending(v => v.Dono).ThenBy(v => v.Usuario.Nome)
            .Select(v => new UsuarioDaLoja(v.UsuarioId, v.Usuario.Nome, v.Usuario.Email, v.Dono,
                v.Dono ? "Dono" : v.Perfil!.Nome, v.Ativo && v.Usuario.Ativo, v.Usuario.UltimoAcesso))
            .ToListAsync();

        var faturas = (await db.FaturasLojas.AsNoTracking().Where(f => f.LojaId == id)
                .OrderByDescending(f => f.Competencia).Take(12).ToListAsync())
            .Select(f => AdminCobrancaController.Resumo(f, loja.NomeFantasia, hoje)).ToList();

        return new DetalheLoja(loja.Id, loja.NomeFantasia, loja.Telefone, loja.Email, loja.Ativa, loja.CriadoEm,
            new PlanoLoja(loja.Mensalidade, loja.DiaVencimento, loja.CobrancaDesde, loja.PrecoConsultaPlaca, loja.ObservacaoCobranca),
            numeros, empresas, usuarios, faturas);
    }

    public class LojaForm
    {
        [Required(ErrorMessage = "Informe o nome da loja.")][MaxLength(150)] public string NomeFantasia { get; set; } = "";
        [MaxLength(20)] public string? Telefone { get; set; }
        [MaxLength(150)][EmailAddress(ErrorMessage = "E-mail inválido.")] public string? Email { get; set; }
        [Range(0, 1_000_000, ErrorMessage = "Mensalidade inválida.")] public decimal Mensalidade { get; set; }
        [Range(1, 28, ErrorMessage = "O vencimento vai do dia 1 ao 28.")] public int DiaVencimento { get; set; } = 10;
        public DateOnly? CobrancaDesde { get; set; }
        [Range(0, 1000, ErrorMessage = "Preço da consulta inválido.")] public decimal PrecoConsultaPlaca { get; set; }
        [MaxLength(500)] public string? ObservacaoCobranca { get; set; }
    }

    /// <summary>Dados de contato e plano (mensalidade, vencimento, consulta de placa).</summary>
    [HttpPut("lojas/{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, LojaForm form)
    {
        var loja = await db.Lojas.FirstOrDefaultAsync(l => l.Id == id);
        if (loja is null) return NotFound();
        static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        loja.NomeFantasia = form.NomeFantasia.Trim();
        loja.Telefone = DocumentoBr.SoDigitos(form.Telefone);
        loja.Email = L(form.Email)?.ToLowerInvariant();
        loja.Mensalidade = Math.Round(form.Mensalidade, 2);
        loja.DiaVencimento = form.DiaVencimento;
        loja.CobrancaDesde = form.CobrancaDesde;
        loja.PrecoConsultaPlaca = Math.Round(form.PrecoConsultaPlaca, 2);
        loja.ObservacaoCobranca = L(form.ObservacaoCobranca);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== EMPRESAS (CNPJ) DA LOJA =====================

    public class EmpresaForm
    {
        [Required(ErrorMessage = "Informe o nome da empresa.")][MaxLength(150)] public string Nome { get; set; } = "";
        [MaxLength(200)] public string? RazaoSocial { get; set; }
        public string? Cnpj { get; set; }
        [MaxLength(100)] public string? Cidade { get; set; }
        [MaxLength(2)] public string? Uf { get; set; }
        public bool Ativa { get; set; } = true;
    }

    [HttpPost("lojas/{id:guid}/empresas")]
    public async Task<IActionResult> CriarEmpresa(Guid id, EmpresaForm form)
    {
        if (!await db.Lojas.AnyAsync(l => l.Id == id)) return NotFound();
        var empresa = new Empresa { LojaId = id, Nome = form.Nome.Trim() };
        var erro = await AplicarEmpresa(id, form, empresa);
        if (erro is not null) return Erro(erro);
        db.Empresas.Add(empresa);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("lojas/{id:guid}/empresas/{empresaId:guid}")]
    public async Task<IActionResult> EditarEmpresa(Guid id, Guid empresaId, EmpresaForm form)
    {
        var empresa = await db.Empresas.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == empresaId && e.LojaId == id && !e.Excluido);
        if (empresa is null) return NotFound();
        if (!form.Ativa && empresa.Principal) return Erro("A empresa principal não pode ser desativada.");
        if (!form.Ativa && await db.Veiculos.IgnoreQueryFilters().AnyAsync(v => v.EmpresaId == empresaId && !v.Excluido &&
                (v.Status == StatusVeiculo.Disponivel || v.Status == StatusVeiculo.Reservado)))
            return Erro("Esta empresa ainda tem carros no estoque. A loja precisa passá-los para outra empresa antes.");
        var erro = await AplicarEmpresa(id, form, empresa);
        if (erro is not null) return Erro(erro);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string?> AplicarEmpresa(Guid lojaId, EmpresaForm form, Empresa e)
    {
        var cnpj = DocumentoBr.SoDigitos(form.Cnpj);
        if (cnpj is not null && !DocumentoBr.CnpjValido(cnpj)) return "CNPJ inválido. Confira os números.";
        var outras = db.Empresas.IgnoreQueryFilters().Where(x => x.LojaId == lojaId && !x.Excluido && x.Id != e.Id);
        if (cnpj is not null && await outras.AnyAsync(x => x.Cnpj == cnpj)) return "Já existe uma empresa com este CNPJ nesta loja.";
        if (await outras.AnyAsync(x => x.Nome == form.Nome.Trim())) return "Já existe uma empresa com este nome nesta loja.";
        e.Nome = form.Nome.Trim();
        e.RazaoSocial = string.IsNullOrWhiteSpace(form.RazaoSocial) ? null : form.RazaoSocial.Trim();
        e.Cnpj = cnpj;
        e.Endereco.Cidade = string.IsNullOrWhiteSpace(form.Cidade) ? null : form.Cidade.Trim();
        e.Endereco.Uf = string.IsNullOrWhiteSpace(form.Uf) ? null : form.Uf.Trim().ToUpperInvariant();
        e.Ativa = form.Ativa || e.Principal;
        return null;
    }

    // ===================== USUÁRIOS (SUPORTE) =====================

    public record SenhaTemporaria(string Senha, string Mensagem);

    /// <summary>
    /// Gera uma senha nova para o usuário e mostra UMA vez para o admin passar a ele.
    /// A senha antiga para de funcionar na hora. Não serve para admin da plataforma.
    /// </summary>
    [HttpPost("usuarios/{id:guid}/redefinir-senha")]
    public async Task<ActionResult<SenhaTemporaria>> RedefinirSenha(Guid id)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (usuario is null) return NotFound();
        if (usuario.AdministradorPlataforma) return Erro("A senha de administrador da plataforma não é trocada por aqui.");
        var senha = GerarSenha();
        usuario.SenhaHash = hasher.HashPassword(usuario, senha);
        await db.SaveChangesAsync();
        return new SenhaTemporaria(senha, $"Senha nova de {usuario.Nome} ({usuario.Email}). Passe por um canal seguro e peça para ele trocar depois.");
    }

    public record AtivoForm(bool Ativo);

    /// <summary>Ativa ou desativa o acesso de um usuário a uma loja (o dono não pode ser desativado).</summary>
    [HttpPut("lojas/{id:guid}/usuarios/{usuarioId:guid}/situacao")]
    public async Task<IActionResult> SituacaoUsuario(Guid id, Guid usuarioId, AtivoForm form)
    {
        var vinculo = await db.UsuarioLojas.IgnoreQueryFilters()
            .FirstOrDefaultAsync(v => v.LojaId == id && v.UsuarioId == usuarioId && !v.Excluido);
        if (vinculo is null) return NotFound();
        if (vinculo.Dono && !form.Ativo) return Erro("O dono da loja não pode ser desativado. Para bloquear a loja toda, desative a loja.");
        vinculo.Ativo = form.Ativo;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>10 caracteres sem os que confundem (0/O, 1/l/I), com letra e número.</summary>
    private static string GerarSenha()
    {
        const string letras = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ";
        const string numeros = "23456789";
        const string todos = letras + numeros;
        var c = new char[10];
        for (var i = 0; i < c.Length; i++) c[i] = todos[RandomNumberGenerator.GetInt32(todos.Length)];
        c[RandomNumberGenerator.GetInt32(5)] = letras[RandomNumberGenerator.GetInt32(letras.Length)];
        c[5 + RandomNumberGenerator.GetInt32(5)] = numeros[RandomNumberGenerator.GetInt32(numeros.Length)];
        return new string(c);
    }
}
