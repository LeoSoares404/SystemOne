using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SystemOne.Api.Placas;

/// <summary>
/// Cliente da API do Consulta de Placa (consultadeplaca.net/api/v1).
/// A chave vem da configuração "ConsultaPlaca:ChaveApi" (user-secrets no PC, variável de ambiente no servidor:
/// ConsultaPlaca__ChaveApi). Nunca vai para o navegador nem para o repositório.
/// </summary>
public class ServicoConsultaPlaca(HttpClient http, IConfiguration config, ILogger<ServicoConsultaPlaca> logger)
{
    public const string ChaveConfiguracao = "ConsultaPlaca:ChaveApi";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        PropertyNameCaseInsensitive = true
    };

    private string? Chave => config[ChaveConfiguracao] is { Length: > 0 } c ? c : null;

    public bool Configurado => Chave is not null;

    /// <summary>Chave de teste (cdp_test_): só aceita as placas TST0001 a TST0003 e nunca cobra.</summary>
    public bool ChaveDeTeste => Chave?.StartsWith("cdp_test_", StringComparison.Ordinal) == true;

    // ----- Formato da resposta do fornecedor (só o que usamos) -----
    public record Preco(decimal? Amount, string? Currency);
    public record Restricoes(bool? Lien, bool? Administrative, bool? Judicial);
    public record VersaoFipe(string? Code, string? Version, decimal? Amount, string? Fuel, int? Score);
    public record Fipe(string? Code, decimal? Amount, List<VersaoFipe>? Versions);
    public record Veiculo(string? Plate, string? Brand, string? Model, string? Version, int? ManufactureYear, int? ModelYear,
        string? Color, string? Fuel, string? Type, string? City, string? State, bool? Theft, Restricoes? Restrictions, Fipe? Fipe);
    public record Lookup(string? Id, string? Status, string? Plate, string? Result, Preco? Price, bool? Free, Veiculo? Vehicle);
    private record Problema(string? Code, string? Title, string? Detail);

    public record Resposta(Lookup? Consulta, string? Erro, HttpStatusCode Status);

    /// <summary>
    /// Consulta a placa. A chave de idempotência é a mesma para a mesma loja + placa + dia:
    /// clicar duas vezes (ou repetir no mesmo dia) não cobra de novo.
    /// </summary>
    public async Task<Resposta> ConsultarAsync(string placa, Guid lojaId, DateOnly dia, CancellationToken ct = default)
    {
        if (Chave is null) return new(null, "A consulta por placa ainda não foi configurada neste sistema.", HttpStatusCode.ServiceUnavailable);

        using var pedido = new HttpRequestMessage(HttpMethod.Post, "lookups")
        {
            Content = JsonContent.Create(new { plate = placa })
        };
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Chave);
        pedido.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        pedido.Headers.Add("Idempotency-Key", ChaveIdempotencia(lojaId, placa, dia).ToString());

        HttpResponseMessage resposta;
        try
        {
            resposta = await http.SendAsync(pedido, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Consulta de placa: falha de rede");
            return new(null, "O serviço de consulta de placa não respondeu. Tente de novo em instantes.", HttpStatusCode.ServiceUnavailable);
        }

        using (resposta)
        {
            if (resposta.IsSuccessStatusCode)
            {
                var lookup = await resposta.Content.ReadFromJsonAsync<Lookup>(Json, ct);
                return new(lookup, null, resposta.StatusCode);
            }

            Problema? problema = null;
            try { problema = await resposta.Content.ReadFromJsonAsync<Problema>(Json, ct); } catch (JsonException) { }
            logger.LogWarning("Consulta de placa recusada: {Status} {Codigo}", (int)resposta.StatusCode, problema?.Code);
            return new(null, Mensagem(problema?.Code, resposta.StatusCode), resposta.StatusCode);
        }
    }

    /// <summary>Mensagens em português para os códigos de erro da API (decidir pelo código, não pelo texto).</summary>
    private string Mensagem(string? codigo, HttpStatusCode status) => codigo switch
    {
        "insufficient_balance" => "Sem saldo no serviço de consulta de placa. Avise o administrador do sistema.",
        "daily_limit_exceeded" => "O limite diário de consultas de placa foi atingido. Tente amanhã ou avise o administrador.",
        "rate_limited" or "idempotency_in_progress" => "Muitas consultas ao mesmo tempo. Espere alguns segundos e tente de novo.",
        "test_plate_required" => "O sistema está com a chave de TESTE: só funcionam as placas TST0001, TST0002 e TST0003.",
        "validation_failed" => "O serviço não aceitou essa placa. Confira se está no formato ABC1234 ou ABC1D23.",
        "missing_api_key" or "invalid_api_key" or "api_key_expired" or "key_paused" or "ip_not_allowed" or "region_not_allowed"
            or "insufficient_scope" =>
            "A chave do serviço de consulta de placa não está funcionando. Avise o administrador do sistema.",
        "service_unavailable" or "internal_error" =>
            "O serviço de consulta de placa está fora do ar agora (nada foi cobrado). Tente de novo em instantes.",
        _ => status == HttpStatusCode.ServiceUnavailable
            ? "O serviço de consulta de placa está fora do ar agora (nada foi cobrado). Tente de novo em instantes."
            : "Não foi possível consultar a placa agora."
    };

    private static Guid ChaveIdempotencia(Guid lojaId, string placa, DateOnly dia)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes($"{lojaId:N}|{placa}|{dia:yyyy-MM-dd}"));
        return new Guid(bytes);
    }
}
