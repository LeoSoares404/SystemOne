using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Domain.Assinaturas;
using SystemOne.Domain.Lojas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Cobrança (admin da plataforma): uma fatura por empresa (CNPJ) e mês =
/// mensalidade + consumo (consultas de placa, comandos de voz da IA) − desconto.
/// O pagamento é marcado à mão (Pix, boleto, transferência); ainda não há integração com banco.
/// </summary>
[ApiController]
[Authorize]
[AdministradorPlataforma]
[Route("api/admin/faturas")]
public class AdminCobrancaController(SystemOneDbContext db) : ControllerBase
{
    private ObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    public record FaturaResumo(Guid Id, Guid LojaId, string Cliente, Guid EmpresaId, string Empresa, string? Cnpj,
        DateOnly Competencia, DateOnly Vencimento, decimal Mensalidade,
        int ConsultasPlaca, decimal PrecoConsultaPlaca, decimal ValorConsultas,
        int ComandosVoz, decimal PrecoComandoVoz, decimal ValorComandosVoz,
        decimal Desconto, decimal Total, string Situacao, int DiasAtraso, DateOnly? PagaEm, string? FormaPagamento, string? Observacao);

    /// <summary>Situação para a tela: Aberta, Atrasada, Paga ou Cancelada.</summary>
    internal static FaturaResumo Resumo(FaturaLoja f, string cliente, Empresa? empresa, DateOnly hoje) => new(
        f.Id, f.LojaId, cliente, f.EmpresaId, empresa?.Nome ?? "—", empresa?.Cnpj,
        f.Competencia, f.Vencimento, f.Mensalidade,
        f.ConsultasPlaca, f.PrecoConsultaPlaca, f.ValorConsultas,
        f.ComandosVoz, f.PrecoComandoVoz, f.ValorComandosVoz,
        f.Desconto, f.Total, f.Vencida(hoje) ? "Atrasada" : f.Status.ToString(), f.DiasAtraso(hoje),
        f.PagaEm, f.FormaPagamento, f.Observacao);

    public record ListaFaturas(DateOnly Competencia, List<FaturaResumo> Itens, decimal Total, decimal Recebido,
        decimal EmAberto, decimal Atrasado, List<FaturaResumo> AtrasadasOutrosMeses, int CnpjsSemFatura);

    /// <summary>Faturas de um mês (padrão: o atual) + as atrasadas de meses anteriores.</summary>
    [HttpGet]
    public async Task<ListaFaturas> Listar(string? competencia)
    {
        var hoje = Relogio.Hoje();
        var mes = Mes(competencia) ?? Cobranca.Competencia(hoje);
        var lojas = await db.Lojas.AsNoTracking().ToDictionaryAsync(l => l.Id);
        var empresas = await db.Empresas.IgnoreQueryFilters().AsNoTracking().Where(e => !e.Excluido).ToDictionaryAsync(e => e.Id);
        FaturaResumo R(FaturaLoja f) => Resumo(f, lojas.TryGetValue(f.LojaId, out var l) ? l.NomeFantasia : "—",
            empresas.GetValueOrDefault(f.EmpresaId), hoje);

        var consumo = await ConsumoDasEmpresas.DoMesAsync(db, mes);
        await AtualizarAbertas(mes, consumo);

        var doMes = await db.FaturasLojas.AsNoTracking().Where(f => f.Competencia == mes).ToListAsync();
        var itens = doMes.Select(R).OrderBy(f => f.Cliente).ThenBy(f => f.Empresa).ToList();
        var antigas = (await db.FaturasLojas.AsNoTracking()
                .Where(f => f.Competencia < mes && f.Status == StatusFatura.Aberta && f.Vencimento < hoje).ToListAsync())
            .Select(R).OrderBy(f => f.Vencimento).ToList();

        var semFatura = empresas.Values.Count(e =>
            Cobranca.Cobra(e, lojas.TryGetValue(e.LojaId, out var l) && l.Ativa, mes, consumo.GetValueOrDefault(e.Id, ConsumoMes.Zero))
            && doMes.All(f => f.EmpresaId != e.Id));

        var validas = itens.Where(f => f.Situacao != "Cancelada").ToList();
        return new ListaFaturas(mes, itens,
            validas.Sum(f => f.Total), validas.Where(f => f.Situacao == "Paga").Sum(f => f.Total),
            validas.Where(f => f.Situacao is "Aberta" or "Atrasada").Sum(f => f.Total),
            validas.Where(f => f.Situacao == "Atrasada").Sum(f => f.Total) + antigas.Sum(f => f.Total),
            antigas, semFatura);
    }

    public record GerarForm(string? Competencia);

    /// <summary>Cria a fatura do mês para cada empresa (CNPJ) com cobrança que ainda não tem fatura no mês.</summary>
    [HttpPost("gerar")]
    public async Task<IActionResult> Gerar(GerarForm form)
    {
        var mes = Mes(form.Competencia) ?? Cobranca.Competencia(Relogio.Hoje());
        var lojasAtivas = await db.Lojas.Where(l => l.Ativa).Select(l => l.Id).ToListAsync();
        var empresas = await db.Empresas.IgnoreQueryFilters().Where(e => !e.Excluido).ToListAsync();
        var jaTem = await db.FaturasLojas.Where(f => f.Competencia == mes).Select(f => f.EmpresaId).ToListAsync();
        var consumo = await ConsumoDasEmpresas.DoMesAsync(db, mes);
        var criadas = 0;
        foreach (var e in empresas.Where(e => !jaTem.Contains(e.Id)))
        {
            var c = consumo.GetValueOrDefault(e.Id, ConsumoMes.Zero);
            if (!Cobranca.Cobra(e, lojasAtivas.Contains(e.LojaId), mes, c)) continue;
            db.FaturasLojas.Add(Cobranca.Gerar(e, mes, c));
            criadas++;
        }
        await db.SaveChangesAsync();
        return Ok(new
        {
            criadas,
            mensagem = criadas == 0 ? "Nenhuma fatura nova: todos os CNPJs com cobrança já têm fatura neste mês."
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
        // O consumo fecha no valor do momento do pagamento
        if (f.Status == StatusFatura.Aberta)
            Cobranca.AtualizarConsumo(f, (await ConsumoDasEmpresas.DoMesAsync(db, f.Competencia)).GetValueOrDefault(f.EmpresaId, ConsumoMes.Zero));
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

    private static DateOnly? Mes(string? texto) =>
        DateOnly.TryParseExact($"{texto}-01", "yyyy-MM-dd", out var d) ? d : null;

    /// <summary>Faturas em aberto do mês mostram o consumo feito até agora.</summary>
    private async Task AtualizarAbertas(DateOnly mes, Dictionary<Guid, ConsumoMes> consumo)
    {
        var abertas = await db.FaturasLojas.Where(f => f.Competencia == mes && f.Status == StatusFatura.Aberta).ToListAsync();
        if (abertas.Count == 0) return;
        foreach (var f in abertas) Cobranca.AtualizarConsumo(f, consumo.GetValueOrDefault(f.EmpresaId, ConsumoMes.Zero));
        await db.SaveChangesAsync();
    }
}
