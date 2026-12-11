using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Comum;
using SystemOne.Domain.Assinaturas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Consumo de cada empresa (CNPJ) no mês: é o que entra na fatura além da mensalidade.
/// - Consultas de placa: cada consulta feita ao fornecedor (as reaproveitadas em 30 dias não contam).
/// - Comandos de voz da IA: entram aqui quando o app com IA existir (por enquanto zero).
/// </summary>
public static class ConsumoDasEmpresas
{
    private static (DateTime De, DateTime Ate) Faixa(DateOnly mes) =>
        (Relogio.InicioDoDiaUtc(mes), Relogio.InicioDoDiaUtc(mes.AddMonths(1)));

    public static async Task<Dictionary<Guid, ConsumoMes>> DoMesAsync(SystemOneDbContext db, DateOnly mes)
    {
        var (de, ate) = Faixa(mes);
        var consultas = await db.ConsultasPlaca.IgnoreQueryFilters()
            .Where(c => !c.Excluido && c.EmpresaId != null && c.ConsultadaEm >= de && c.ConsultadaEm < ate)
            .GroupBy(c => c.EmpresaId!.Value).Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N);
        return consultas.ToDictionary(x => x.Key, x => new ConsumoMes(x.Value, 0));
    }

    /// <summary>Quanto a Origin pagou aos fornecedores no mês (custo real, para ver a margem do consumo).</summary>
    public static async Task<decimal> CustoDoMesAsync(SystemOneDbContext db, DateOnly mes)
    {
        var (de, ate) = Faixa(mes);
        return await db.ConsultasPlaca.IgnoreQueryFilters()
            .Where(c => !c.Excluido && c.ConsultadaEm >= de && c.ConsultadaEm < ate)
            .SumAsync(c => c.Preco ?? 0);
    }
}
