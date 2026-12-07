using Microsoft.AspNetCore.Mvc;

namespace SystemOne.Api.Comum;

/// <summary>
/// Traduz os erros automáticos do ASP.NET (JSON inválido, número grande demais...)
/// para mensagens que o usuário da loja entende.
///
/// Antes: "The JSON value could not be converted to System.Nullable`1[System.Int32]. Path: $.portas"
/// Depois: "O valor informado em "portas" é inválido."
/// </summary>
public static class RespostaDeValidacao
{
    public static IActionResult Criar(ActionContext contexto)
    {
        var estado = contexto.ModelState;
        var erros = new Dictionary<string, string[]>();
        var temErroDeJson = estado.Keys.Any(k => k.StartsWith('$'));

        foreach (var (chave, entrada) in estado)
        {
            if (entrada.Errors.Count == 0) continue;

            if (chave.StartsWith('$'))
            {
                // "$.portas" → "portas"
                var campo = chave.TrimStart('$', '.');
                erros[campo] = [string.IsNullOrEmpty(campo)
                    ? "Os dados enviados estão em um formato inválido."
                    : $"O valor informado em \"{campo}\" é inválido."];
                continue;
            }

            // Quando o JSON quebra, o ASP.NET também reclama que o objeto inteiro (ex.: "form") está
            // faltando. Essa mensagem só confunde, então é descartada.
            if (temErroDeJson && !chave.Contains('.') && entrada.Errors.All(e => e.ErrorMessage.EndsWith("field is required.")))
                continue;

            erros[chave] = entrada.Errors
                .Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Valor inválido." : e.ErrorMessage)
                .ToArray();
        }

        var problema = new ValidationProblemDetails(erros)
        {
            Title = "Confira os dados informados.",
            Status = StatusCodes.Status400BadRequest
        };
        return new BadRequestObjectResult(problema);
    }
}
