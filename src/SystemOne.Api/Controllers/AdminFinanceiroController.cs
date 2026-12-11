using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Domain.Assinaturas;
using SystemOne.Domain.Plataforma;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Financeiro da própria Origin Systems (admin da plataforma):
/// despesas (servidor, APIs, domínio, IA...), contas fixas que se repetem sozinhas,
/// o que está em dia, vence logo ou atrasou, e o resultado do mês (faturas recebidas − despesas pagas).
/// </summary>
[ApiController]
[Authorize]
[AdministradorPlataforma]
[Route("api/admin/financeiro")]
public class AdminFinanceiroController(SystemOneDbContext db) : ControllerBase
{
    private ObjectResult Erro(string mensagem) => BadRequest(new { mensagem });
    private static string? L(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // ===================== DESPESAS =====================

    public record DespesaResposta(Guid Id, string Descricao, string? Fornecedor, CategoriaDespesaPlataforma Categoria,
        decimal Valor, DateOnly Vencimento, bool Paga, DateOnly? PagaEm, decimal? ValorPago, decimal ValorEfetivo,
        string? FormaPagamento, string? Observacao, Guid? ContaFixaId, string? Frequencia, SituacaoDespesa Situacao, int DiasAtraso, int DiasParaVencer);

    public record ResumoFinanceiro(DateOnly Mes,
        decimal EntrouMes, decimal AReceberMes, decimal PagoMes, decimal APagarMes, decimal Resultado,
        decimal Vencidas, int QtdVencidas, decimal VenceLogo, int QtdVenceLogo, decimal CustoConsultasMes,
        decimal ContasFixasPorMes);

    public record ListaDespesas(ResumoFinanceiro Resumo, List<DespesaResposta> Itens);

    /// <summary>
    /// Despesas do mês (pelo vencimento). situacao: abertas (padrão), vencidas (de qualquer mês), pagas, todas.
    /// Antes, gera as despesas das contas fixas até o fim do mês seguinte.
    /// </summary>
    [HttpGet("despesas")]
    public async Task<ListaDespesas> Despesas(string? mes, string? situacao)
    {
        var hoje = Relogio.Hoje();
        var inicio = Mes(mes) ?? new DateOnly(hoje.Year, hoje.Month, 1);
        var fim = inicio.AddMonths(1).AddDays(-1);
        await GerarContasFixas(new[] { fim, new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(2).AddDays(-1) }.Max());

        var q = db.DespesasPlataforma.AsNoTracking();
        q = situacao switch
        {
            "vencidas" => q.Where(d => !d.Paga && d.Vencimento < hoje),
            "pagas" => q.Where(d => d.Paga && d.Vencimento >= inicio && d.Vencimento <= fim),
            "todas" => q.Where(d => d.Vencimento >= inicio && d.Vencimento <= fim),
            _ => q.Where(d => !d.Paga && d.Vencimento >= inicio && d.Vencimento <= fim)
        };
        var lista = await q.OrderBy(d => d.Vencimento).ThenBy(d => d.Descricao).ToListAsync();
        var frequencias = await db.ContasFixasPlataforma.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Frequencia);

        return new ListaDespesas(await Resumo(inicio, fim, hoje),
            lista.Select(d => Resposta(d, hoje, d.ContaFixaId is { } cf && frequencias.TryGetValue(cf, out var f) ? f.ToString() : null)).ToList());
    }

    private async Task<ResumoFinanceiro> Resumo(DateOnly inicio, DateOnly fim, DateOnly hoje)
    {
        var despesas = db.DespesasPlataforma.AsNoTracking();
        var pagoMes = await despesas.Where(d => d.Paga && d.PagaEm >= inicio && d.PagaEm <= fim).SumAsync(d => d.ValorPago ?? d.Valor);
        var aPagar = await despesas.Where(d => !d.Paga && d.Vencimento >= inicio && d.Vencimento <= fim).SumAsync(d => d.Valor);
        var vencidas = await despesas.Where(d => !d.Paga && d.Vencimento < hoje).Select(d => d.Valor).ToListAsync();
        var limite = hoje.AddDays(DespesaPlataforma.DiasAviso);
        var logo = await despesas.Where(d => !d.Paga && d.Vencimento >= hoje && d.Vencimento <= limite).Select(d => d.Valor).ToListAsync();

        // Entradas: faturas dos clientes (pagas no mês; em aberto da competência)
        var faturasPagas = await db.FaturasLojas.AsNoTracking()
            .Where(f => f.Status == StatusFatura.Paga && f.PagaEm >= inicio && f.PagaEm <= fim).ToListAsync();
        var faturasAbertas = await db.FaturasLojas.AsNoTracking()
            .Where(f => f.Status == StatusFatura.Aberta && f.Competencia == inicio).ToListAsync();
        var entrou = faturasPagas.Sum(f => f.Total);

        var fixas = await db.ContasFixasPlataforma.AsNoTracking().Where(c => c.Ativa).ToListAsync();
        var porMes = fixas.Sum(c => c.Frequencia == FrequenciaContaFixa.Anual ? Math.Round(c.Valor / 12, 2) : c.Valor);

        return new ResumoFinanceiro(inicio, entrou, faturasAbertas.Sum(f => f.Total), pagoMes, aPagar, entrou - pagoMes,
            vencidas.Sum(), vencidas.Count, logo.Sum(), logo.Count,
            await ConsumoDasEmpresas.CustoDoMesAsync(db, inicio), porMes);
    }

    public class DespesaForm
    {
        [Required(ErrorMessage = "Informe a descrição.")][MaxLength(150)] public string Descricao { get; set; } = "";
        [MaxLength(150)] public string? Fornecedor { get; set; }
        public CategoriaDespesaPlataforma Categoria { get; set; } = CategoriaDespesaPlataforma.Outros;
        [Range(0.01, 10_000_000, ErrorMessage = "Informe o valor.")] public decimal Valor { get; set; }
        [Required(ErrorMessage = "Informe o vencimento.")] public DateOnly? Vencimento { get; set; }
        [MaxLength(500)] public string? Observacao { get; set; }
        /// <summary>Repetir: vira conta fixa (Mensal ou Anual) a partir deste vencimento.</summary>
        public FrequenciaContaFixa? Repetir { get; set; }
        /// <summary>Até quando repetir (vazio = sem fim).</summary>
        public DateOnly? RepetirAte { get; set; }
    }

    [HttpPost("despesas")]
    public async Task<IActionResult> CriarDespesa(DespesaForm form)
    {
        if (!Enum.IsDefined(form.Categoria)) return Erro("Categoria inválida.");
        var venc = form.Vencimento!.Value;
        if (form.Repetir is { } freq)
        {
            if (!Enum.IsDefined(freq)) return Erro("Repetição inválida.");
            var conta = new ContaFixa
            {
                Descricao = form.Descricao.Trim(), Fornecedor = L(form.Fornecedor), Categoria = form.Categoria,
                Valor = Math.Round(form.Valor, 2), Frequencia = freq, DiaVencimento = Math.Min(venc.Day, 28),
                MesVencimento = freq == FrequenciaContaFixa.Anual ? venc.Month : null,
                Inicio = venc, Fim = form.RepetirAte, Observacao = L(form.Observacao)
            };
            db.ContasFixasPlataforma.Add(conta);
            await db.SaveChangesAsync();
            var hojeCriacao = Relogio.Hoje();
            await GerarContasFixas(new DateOnly(hojeCriacao.Year, hojeCriacao.Month, 1).AddMonths(2).AddDays(-1));
            return Ok(new { mensagem = $"Conta fixa criada: \"{conta.Descricao}\" {(freq == FrequenciaContaFixa.Mensal ? "todo mês" : "todo ano")} no dia {conta.DiaVencimento}." });
        }
        db.DespesasPlataforma.Add(new DespesaPlataforma
        {
            Descricao = form.Descricao.Trim(), Fornecedor = L(form.Fornecedor), Categoria = form.Categoria,
            Valor = Math.Round(form.Valor, 2), Vencimento = venc, Observacao = L(form.Observacao)
        });
        await db.SaveChangesAsync();
        return Ok(new { mensagem = "Despesa lançada." });
    }

    [HttpPut("despesas/{id:guid}")]
    public async Task<IActionResult> EditarDespesa(Guid id, DespesaForm form)
    {
        var d = await db.DespesasPlataforma.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        if (d.Paga) return Erro("Despesa paga: estorne antes de alterar.");
        if (!Enum.IsDefined(form.Categoria)) return Erro("Categoria inválida.");
        d.Descricao = form.Descricao.Trim();
        d.Fornecedor = L(form.Fornecedor);
        d.Categoria = form.Categoria;
        d.Valor = Math.Round(form.Valor, 2);
        d.Vencimento = form.Vencimento!.Value;
        d.Observacao = L(form.Observacao);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Apaga uma despesa em aberto. Se for de conta fixa, só aquele mês (não volta a ser gerada).</summary>
    [HttpDelete("despesas/{id:guid}")]
    public async Task<IActionResult> ExcluirDespesa(Guid id)
    {
        var d = await db.DespesasPlataforma.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        if (d.Paga) return Erro("Despesa paga não pode ser apagada. Estorne antes, se foi lançada errado.");
        d.Excluido = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    public class PagarForm
    {
        public DateOnly? Data { get; set; }
        [Range(0, 10_000_000)] public decimal? ValorPago { get; set; }
        [MaxLength(50)] public string? Forma { get; set; }
    }

    [HttpPost("despesas/{id:guid}/pagar")]
    public async Task<IActionResult> Pagar(Guid id, PagarForm form)
    {
        var d = await db.DespesasPlataforma.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        d.Pagar(form.Data ?? Relogio.Hoje(), form.ValorPago, form.Forma);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("despesas/{id:guid}/estornar")]
    public async Task<IActionResult> Estornar(Guid id)
    {
        var d = await db.DespesasPlataforma.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        d.Estornar();
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== CONTAS FIXAS =====================

    public record ContaFixaResposta(Guid Id, string Descricao, string? Fornecedor, CategoriaDespesaPlataforma Categoria,
        decimal Valor, FrequenciaContaFixa Frequencia, int DiaVencimento, int? MesVencimento, DateOnly Inicio, DateOnly? Fim,
        bool Ativa, string? Observacao, DateOnly? ProximoVencimento, string? SituacaoProxima, decimal PorMes);

    [HttpGet("contas-fixas")]
    public async Task<List<ContaFixaResposta>> ContasFixas()
    {
        var hoje = Relogio.Hoje();
        await GerarContasFixas(new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(2).AddDays(-1));
        var contas = await db.ContasFixasPlataforma.AsNoTracking().OrderByDescending(c => c.Ativa).ThenBy(c => c.Descricao).ToListAsync();
        // Próxima despesa em aberto de cada conta (a mais antiga: se tem atrasada, é ela)
        var abertas = await db.DespesasPlataforma.AsNoTracking().Where(d => d.ContaFixaId != null && !d.Paga)
            .OrderBy(d => d.Vencimento).ToListAsync();
        return contas.Select(c =>
        {
            var prox = abertas.FirstOrDefault(d => d.ContaFixaId == c.Id);
            return new ContaFixaResposta(c.Id, c.Descricao, c.Fornecedor, c.Categoria, c.Valor, c.Frequencia, c.DiaVencimento,
                c.MesVencimento, c.Inicio, c.Fim, c.Ativa, c.Observacao, prox?.Vencimento, prox?.Situacao(hoje).ToString(),
                c.Frequencia == FrequenciaContaFixa.Anual ? Math.Round(c.Valor / 12, 2) : c.Valor);
        }).ToList();
    }

    public class ContaFixaForm
    {
        [Required(ErrorMessage = "Informe a descrição.")][MaxLength(150)] public string Descricao { get; set; } = "";
        [MaxLength(150)] public string? Fornecedor { get; set; }
        public CategoriaDespesaPlataforma Categoria { get; set; } = CategoriaDespesaPlataforma.Outros;
        [Range(0, 10_000_000)] public decimal Valor { get; set; }
        public FrequenciaContaFixa Frequencia { get; set; } = FrequenciaContaFixa.Mensal;
        [Range(1, 28, ErrorMessage = "O vencimento vai do dia 1 ao 28.")] public int DiaVencimento { get; set; } = 10;
        [Range(1, 12)] public int? MesVencimento { get; set; }
        public DateOnly? Inicio { get; set; }
        public DateOnly? Fim { get; set; }
        public bool Ativa { get; set; } = true;
        [MaxLength(500)] public string? Observacao { get; set; }
    }

    [HttpPost("contas-fixas")]
    public async Task<IActionResult> CriarContaFixa(ContaFixaForm form)
    {
        var c = new ContaFixa { Descricao = form.Descricao.Trim(), Inicio = form.Inicio ?? Relogio.Hoje() };
        var erro = AplicarConta(form, c);
        if (erro is not null) return Erro(erro);
        db.ContasFixasPlataforma.Add(c);
        await db.SaveChangesAsync();
        var hoje = Relogio.Hoje();
        await GerarContasFixas(new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(2).AddDays(-1));
        return NoContent();
    }

    /// <summary>Altera a conta fixa. As despesas em aberto que ainda vão vencer passam a ter os dados novos.</summary>
    [HttpPut("contas-fixas/{id:guid}")]
    public async Task<IActionResult> EditarContaFixa(Guid id, ContaFixaForm form)
    {
        var c = await db.ContasFixasPlataforma.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        var erro = AplicarConta(form, c);
        if (erro is not null) return Erro(erro);

        var hoje = Relogio.Hoje();
        var futuras = await db.DespesasPlataforma.Where(d => d.ContaFixaId == id && !d.Paga && d.Vencimento >= hoje).ToListAsync();
        foreach (var d in futuras)
        {
            // Some se a conta foi desativada ou a data não bate mais com a frequência/dia; senão, atualiza
            var aindaVale = c.Ativa && c.Vencimentos(d.Vencimento, d.Vencimento).Any();
            if (!aindaVale) { d.Excluido = true; continue; }
            d.Descricao = c.Descricao; d.Fornecedor = c.Fornecedor; d.Categoria = c.Categoria; d.Valor = c.Valor;
        }
        await db.SaveChangesAsync();
        await GerarContasFixas(new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(2).AddDays(-1));
        return NoContent();
    }

    private static string? AplicarConta(ContaFixaForm f, ContaFixa c)
    {
        if (!Enum.IsDefined(f.Categoria)) return "Categoria inválida.";
        if (!Enum.IsDefined(f.Frequencia)) return "Frequência inválida.";
        if (f.Frequencia == FrequenciaContaFixa.Anual && f.MesVencimento is null) return "Conta anual: informe o mês do vencimento.";
        if (f.Fim is not null && f.Inicio is not null && f.Fim < f.Inicio) return "O fim é antes do início.";
        c.Descricao = f.Descricao.Trim();
        c.Fornecedor = L(f.Fornecedor);
        c.Categoria = f.Categoria;
        c.Valor = Math.Round(f.Valor, 2);
        c.Frequencia = f.Frequencia;
        c.DiaVencimento = f.DiaVencimento;
        c.MesVencimento = f.Frequencia == FrequenciaContaFixa.Anual ? f.MesVencimento : null;
        if (f.Inicio is not null) c.Inicio = f.Inicio.Value;
        c.Fim = f.Fim;
        c.Ativa = f.Ativa;
        c.Observacao = L(f.Observacao);
        return null;
    }

    // ===================== apoio =====================

    /// <summary>Cria as despesas das contas fixas ativas que ainda não existem, até a data (inclusive).
    /// Uma despesa apagada não volta (conta como já gerada).</summary>
    private async Task GerarContasFixas(DateOnly ate)
    {
        var contas = await db.ContasFixasPlataforma.Where(c => c.Ativa).ToListAsync();
        if (contas.Count == 0) return;
        var ids = contas.Select(c => c.Id).ToList();
        var existentes = (await db.DespesasPlataforma.IgnoreQueryFilters()
                .Where(d => d.ContaFixaId != null && ids.Contains(d.ContaFixaId.Value))
                .Select(d => new { d.ContaFixaId, d.Vencimento }).ToListAsync())
            .Select(x => (x.ContaFixaId!.Value, x.Vencimento)).ToHashSet();
        var novas = 0;
        foreach (var c in contas)
            foreach (var v in c.Vencimentos(c.Inicio, ate))
                if (existentes.Add((c.Id, v))) { db.DespesasPlataforma.Add(DespesaPlataforma.DaContaFixa(c, v)); novas++; }
        if (novas > 0) await db.SaveChangesAsync();
    }

    private static DespesaResposta Resposta(DespesaPlataforma d, DateOnly hoje, string? frequencia) => new(
        d.Id, d.Descricao, d.Fornecedor, d.Categoria, d.Valor, d.Vencimento, d.Paga, d.PagaEm, d.ValorPago, d.ValorEfetivo,
        d.FormaPagamento, d.Observacao, d.ContaFixaId, frequencia, d.Situacao(hoje), d.DiasAtraso(hoje),
        Math.Max(0, d.Vencimento.DayNumber - hoje.DayNumber));

    private static DateOnly? Mes(string? texto) =>
        DateOnly.TryParseExact($"{texto}-01", "yyyy-MM-dd", out var d) ? d : null;
}
