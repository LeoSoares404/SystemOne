using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using SystemOne.Api.Auth;
using SystemOne.Domain.Usuarios;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Repassa consultas da tabela FIPE (API pública parallelum.com.br) para o front-end.
///
/// Por que passar pela nossa API em vez de o navegador chamar direto?
/// - Guardamos as respostas em cache: a tabela só muda uma vez por mês, e a API
///   pública tem limite de consultas por dia. Com cache, todas as lojas dividem a mesma consulta.
/// - Se um dia trocarmos de fornecedor (ex.: uma API paga), o front não muda nada.
/// </summary>
[ApiController]
[Authorize]
[Permissao(Permissoes.EstoqueEditar)]
[Route("api/fipe")]
public class FipeController(IHttpClientFactory httpClientFactory, IMemoryCache cache, ILogger<FipeController> logger)
    : ControllerBase
{
    public const string NomeHttpClient = "fipe";

    private static readonly HashSet<string> TiposValidos = ["carros", "motos", "caminhoes"];

    [HttpGet("{tipo}/marcas")]
    public Task<IActionResult> Marcas(string tipo) =>
        Consultar(tipo, $"{tipo}/marcas");

    [HttpGet("{tipo}/marcas/{marca}/modelos")]
    public Task<IActionResult> Modelos(string tipo, string marca) =>
        Consultar(tipo, $"{tipo}/marcas/{Uri.EscapeDataString(marca)}/modelos");

    [HttpGet("{tipo}/marcas/{marca}/modelos/{modelo}/anos")]
    public Task<IActionResult> Anos(string tipo, string marca, string modelo) =>
        Consultar(tipo, $"{tipo}/marcas/{Uri.EscapeDataString(marca)}/modelos/{Uri.EscapeDataString(modelo)}/anos");

    [HttpGet("{tipo}/marcas/{marca}/modelos/{modelo}/anos/{ano}")]
    public Task<IActionResult> Valor(string tipo, string marca, string modelo, string ano) =>
        Consultar(tipo,
            $"{tipo}/marcas/{Uri.EscapeDataString(marca)}/modelos/{Uri.EscapeDataString(modelo)}/anos/{Uri.EscapeDataString(ano)}");

    private async Task<IActionResult> Consultar(string tipo, string caminho)
    {
        if (!TiposValidos.Contains(tipo))
            return BadRequest(new { mensagem = "Tipo inválido. Use carros, motos ou caminhoes." });

        if (cache.TryGetValue(caminho, out string? json))
            return Content(json!, "application/json");

        try
        {
            var http = httpClientFactory.CreateClient(NomeHttpClient);
            using var resposta = await http.GetAsync(caminho);

            if (!resposta.IsSuccessStatusCode)
            {
                logger.LogWarning("FIPE respondeu {Status} para {Caminho}", (int)resposta.StatusCode, caminho);
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { mensagem = "A consulta à tabela FIPE não respondeu agora. Preencha manualmente ou tente mais tarde." });
            }

            json = await resposta.Content.ReadAsStringAsync();
            cache.Set(caminho, json, TimeSpan.FromHours(12));
            return Content(json, "application/json");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Falha ao consultar a FIPE em {Caminho}", caminho);
            return StatusCode(StatusCodes.Status502BadGateway,
                new { mensagem = "Sem conexão com a tabela FIPE. Preencha manualmente ou tente mais tarde." });
        }
    }
}
