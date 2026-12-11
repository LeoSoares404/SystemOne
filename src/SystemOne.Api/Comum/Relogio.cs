namespace SystemOne.Api.Comum;

/// <summary>
/// "Hoje" no fuso da loja. O servidor roda em UTC; sem isso, depois das 20h
/// (horário de MS) o sistema já acharia que é o dia seguinte.
/// Por enquanto o fuso é fixo; no futuro vira uma configuração da Loja.
/// </summary>
public static class Relogio
{
    private static readonly TimeZoneInfo FusoPadrao = TimeZoneInfo.FindSystemTimeZoneById("America/Campo_Grande");

    public static DateOnly Hoje() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, FusoPadrao));

    /// <summary>Meia-noite (no fuso da loja) do dia, em UTC: para filtrar campos DateTime por dia/mês.</summary>
    public static DateTime InicioDoDiaUtc(DateOnly dia) =>
        TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), FusoPadrao);
}
