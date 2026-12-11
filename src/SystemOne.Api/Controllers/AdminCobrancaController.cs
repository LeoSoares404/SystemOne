using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Domain.Assinaturas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Cobrança das lojas (admin da plataforma): faturas mensais = mensalidade + consultas de placa − desconto.
/// O pagamento é marcado à mão (Pix, boleto, transferência); ainda não há integração com banco.
/// </summary>
[ApiController]
[Authorize]
[AdministradorPlataforma]
[Route("api/admin/faturas")]
public class AdminCobrancaController(SystemOneDbContext db) : ControllerBase
{
    private ObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    public record FaturaResumo(Guid Id, Guid LojaId, string Loja, DateOnly Competencia, DateOnly Vencimento,
        decimal Mensalidade, int ConsultasPlaca, decimal PrecoConsultaPlaca, decimal ValorConsultas, decimal Desconto, decimal Total,
        string Situacao, int DiasAtraso, DateOnly? PagaEm, string? FormaPagamento, string? Observacao);

    /// <summary>Situação para a tela: Aberta, Atrasada, Paga ou Cancelada.</summary>
    internal static FaturaResumo Resumo(FaturaLoja f, string loja, DateOnly hoje) => new(
        f.Id, f.LojaId, loja, f.Competencia, f.Vencimento, f.Mensalidade, f.ConsultasPlaca, f.PrecoConsultaPlaca,
        f.ValorConsultas, f.Desconto, f.Total,
        f.Vencida(hoje) ? "Atrasada" : f.Status.ToString(), f.DiasAtraso(hoje), f.PagaEm, f.FormaPagamento, f.Observacao);

    public record ListaFaturas(DateOnly Competencia, List<FaturaResumo> Itens, decimal Total, decimal Recebido,
        decimal EmAberto, decimal Atrasado, List<FaturaResumo> AtrasadasOutrosMeses, int LojasSemFatura);

    /// <summary>Faturas de um mês (padrão: o atual) + as atrasadas de meses anteriores.</summary>
    [HttpGet]
    public async Task<ListaFaturas> Listar(string? competencia)
    {
        var hoje = Relogio.Hoje();
        var mes = Mes(competencia) ?? Cobranca.Competencia(hoje);
        var nomes = await db.Lojas.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.NomeFantasia);
        string Nome(Guid id) => nomes.GetValueOrDefault(id, "—");

        // Fatura aberta do mês: mostra as consultas feitas até agora
        await AtualizarConsultasAbertas(mes);

        var doMes = await db.FaturasLojas.AsNoTracking().Where(f => f.Competencia == mes).ToListAsync();
        var itens = doMes.Select(f => Resumo(f, Nome(f.LojaId), hoje)).OrderBy(f => f.Loja).ToList();
        var antigas = (await db.FaturasLojas.AsNoTracking()
                .Where(f => f.Competencia < mes && f.Status == StatusFatura.Aberta && f.Vencimento < hoje).ToListAsync())
            .Select(f => Resumo(f, Nome(f.LojaId), hoje)).OrderBy(f => f.Vencimento).ToList();

        var lojas = await db.Lojas.AsNoTracking().ToListAsync();
        var consultas = await ConsultasDoMes(mes);
        var semFatura = lojas.Count(l => Cobranca.Cobra(l, mes, consultas.GetValueOrDefault(l.Id)) && doMes.All(f => f.LojaId != l.Id));

        var validas = itens.Where(f => f.Situacao != "Cancelada").ToList();
        return new ListaFaturas(mes, itens,
            validas.Sum(f => f.Total), validas.Where(f => f.Situacao == "Paga").Sum(f => f.Total),
            validas.Where(f => f.Situacao is "Aberta" or "Atrasada").Sum(f => f.Total),
            validas.Where(f => f.Situacao == "Atrasada").Sum(f => f.Total) + antigas.Sum(f => f.Total),
            antigas, semFatura);
    }

    public record GerarForm(string? Competencia);

    /// <summary>Cria a fatura do mês para cada loja ativa que tem algo a cobrar e ainda não tem fatura no mês.</summary>
    [HttpPost("gerar")]
    public async Task<IActionResult> Gerar(GerarForm form)
    {
        var mes = Mes(form.Competencia) ?? Cobranca.Competencia(Relogio.Hoje());
        var lojas = await db.Lojas.ToListAsync();
        var jaTem = await db.FaturasLojas.Where(f => f.Competencia == mes).Select(f => f.LojaId).ToListAsync();
        var consultas = await ConsultasDoMes(mes);
        var criadas = 0;
        foreach (var loja in lojas.Where(l => !jaTem.Contains(l.Id)))
        {
            var n = consultas.GetValueOrDefault(loja.Id);
            if (!Cobranca.Cobra(loja, mes, n)) continue;
            db.FaturasLojas.Add(Cobranca.Gerar(loja, mes, n));
            criadas++;
        }
        await db.SaveChangesAsync();
        return Ok(new
        {
            criadas,
            mensagem = criadas == 0 ? "Nenhuma fatura nova: todas as lojas com cobrança já têm fatura neste mês."
                : $"{criadas} {(criadas == 1 ? "fatura criada" : "faturas criadas")}."
        });
    }

    public class FaturaForm
    {
        [Required] public DateOnly Vencimento { get; set; }
        [Range(0, 1_000_000)] public decimal Mensalidade { get; set; }
        [Range(0, 1_000_000)] public decimal Desconto { get; set; }
        [MaxLength(500)] public string? Observacao { get; set; }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, FaturaForm form)
    {
        var f = await db.FaturasLojas.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();
        if (f.Status != StatusFatura.Aberta) return Erro("Só dá para alterar fatura em aberto. Reabra antes.");
        f.Vencimento = form.Vencimento;
        f.Mensalidade = Math.Round(form.Mensalidade, 2);
        f.Desconto = Math.Round(form.Desconto, 2);
        f.Observacao = string.IsNullOrWhiteSpace(form.Observacao) ? null : form.Observacao.Trim();
        await db.SaveChangesAsync();
        return NoContent();
    }

    public class PagarForm
    {
        public DateOnly? Data { get; set; }
        [MaxLength(50)] public string? Forma { get; set; }
    }

    [HttpPost("{id:guid}/pagar")]
    public async Task<IActionResult> Pagar(Guid id, PagarForm form)
    {
        var f = await db.FaturasLojas.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();
        if (f.Status == StatusFatura.Cancelada) return Erro("Fatura cancelada não pode ser paga.");
        // As consultas ficam fechadas no valor do momento do pagamento
        if (f.Status == StatusFatura.Aberta)
            Cobranca.AtualizarConsultas(f, await ConsultasDaLoja(f.LojaId, f.Competencia));
        f.Pagar(form.Data ?? Relogio.Hoje(), form.Forma);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/reabrir")]
    public async Task<IActionResult> Reabrir(Guid id)
    {
        var f = await db.FaturasLojas.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();
        f.Reabrir();
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/cancelar")]
    public async Task<IActionResult> Cancelar(Guid id)
    {
        var f = await db.FaturasLojas.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return NotFound();
        if (f.Status == StatusFatura.Paga) return Erro("Fatura paga não pode ser cancelada. Reabra antes, se o pagamento foi lançado errado.");
        f.Status = StatusFatura.Cancelada;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- apoio ----------

    private static DateOnly? Mes(string? texto) =>
        DateOnly.TryParseExact($"{texto}-01", "yyyy-MM-dd", out var d) ? d : null;

    /// <summary>Consultas de placa feitas (não reaproveitadas) por loja no mês.</summary>
    private async Task<Dictionary<Guid, int>> ConsultasDoMes(DateOnly mes)
    {
        var de = Relogio.InicioDoDiaUtc(mes);
        var ate = Relogio.InicioDoDiaUtc(mes.AddMonths(1));
        return await db.ConsultasPlaca.IgnoreQueryFilters()
            .Where(c => !c.Excluido && c.ConsultadaEm >= de && c.ConsultadaEm < ate)
            .GroupBy(c => c.LojaId).Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N);
    }

    private async Task<int> ConsultasDaLoja(Guid lojaId, DateOnly mes) =>
        (await ConsultasDoMes(mes)).GetValueOrDefault(lojaId);

    private async Task AtualizarConsultasAbertas(DateOnly mes)
    {
        var abertas = await db.FaturasLojas.Where(f => f.Competencia == mes && f.Status == StatusFatura.Aberta).ToListAsync();
        if (abertas.Count == 0) return;
        var consultas = await ConsultasDoMes(mes);
        foreach (var f in abertas) Cobranca.AtualizarConsultas(f, consultas.GetValueOrDefault(f.LojaId));
        await db.SaveChangesAsync();
    }
}
