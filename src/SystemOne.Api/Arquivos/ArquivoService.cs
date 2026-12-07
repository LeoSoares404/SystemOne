using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SystemOne.Domain.Arquivos;
using SystemOne.Infrastructure.Arquivos;
using SystemOne.Infrastructure.Data;
using SystemOne.Infrastructure.Tenancy;

namespace SystemOne.Api.Arquivos;

/// <summary>
/// Único lugar do sistema que recebe e entrega arquivos.
/// Veículo, cliente, venda... todos usam este serviço (decisão B2).
/// </summary>
public class ArquivoService(SystemOneDbContext db, IArmazenamentoArquivos armazenamento, ILojaAtual lojaAtual)
{
    public const long TamanhoMaximo = 15 * 1024 * 1024; // 15 MB

    /// <summary>
    /// Tipos aceitos, reconhecidos pelos primeiros bytes do arquivo (a "assinatura").
    /// Não confiamos na extensão nem no tipo que o navegador informa: um ".pdf" pode ser qualquer coisa.
    /// </summary>
    private static readonly (string Tipo, string Extensao, Func<byte[], bool> Confere)[] Assinaturas =
    [
        ("application/pdf", ".pdf", b => b.Length >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46), // %PDF
        ("image/jpeg", ".jpg", b => b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF),
        ("image/png", ".png", b => b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47),
        ("image/webp", ".webp", b => b.Length >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                                    && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50), // RIFF....WEBP
    ];

    public record Resultado(Arquivo? Arquivo, string? Erro);

    /// <summary>Valida, grava o conteúdo e adiciona o registro Arquivo ao DbContext (sem salvar).</summary>
    public async Task<Resultado> ReceberAsync(IFormFile envio, ClaimsPrincipal usuario, CancellationToken ct = default)
    {
        if (envio.Length == 0)
            return new(null, "O arquivo está vazio.");
        if (envio.Length > TamanhoMaximo)
            return new(null, "O arquivo passa de 15 MB. Envie um arquivo menor ou uma foto com menos resolução.");

        var cabecalho = new byte[12];
        int lidos;
        await using (var leitura = envio.OpenReadStream())
            lidos = await leitura.ReadAtLeastAsync(cabecalho, cabecalho.Length, throwOnEndOfStream: false, ct);

        var inicio = cabecalho[..lidos];
        var tipo = Assinaturas.FirstOrDefault(a => a.Confere(inicio));
        if (tipo.Tipo is null)
            return new(null, "Formato não aceito. Envie PDF, JPG, PNG ou WEBP.");

        var lojaId = lojaAtual.LojaId ?? throw new InvalidOperationException("Sem loja logada.");
        var agora = DateTime.UtcNow;
        var caminho = $"{lojaId}/{agora:yyyy}/{agora:MM}/{Guid.CreateVersion7()}{tipo.Extensao}";

        await using (var conteudo = envio.OpenReadStream())
            await armazenamento.SalvarAsync(caminho, conteudo, ct);

        Guid.TryParse(usuario.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId);

        var arquivo = new Arquivo
        {
            NomeOriginal = NomeSeguro(envio.FileName, tipo.Extensao),
            Caminho = caminho,
            TipoConteudo = tipo.Tipo,
            TamanhoBytes = envio.Length,
            EnviadoPorUsuarioId = usuarioId == Guid.Empty ? null : usuarioId,
            EnviadoPorNome = usuario.FindFirst(ClaimTypes.Name)?.Value
        };
        db.Arquivos.Add(arquivo);
        return new(arquivo, null);
    }

    public Task<Stream?> AbrirAsync(Arquivo arquivo, CancellationToken ct = default) =>
        armazenamento.AbrirAsync(arquivo.Caminho, ct);

    /// <summary>Só o nome (sem pastas), sem caracteres estranhos e com a extensão certa.</summary>
    private static string NomeSeguro(string? nome, string extensao)
    {
        var baseNome = Path.GetFileNameWithoutExtension(Path.GetFileName(nome ?? ""));
        var limpo = new string(baseNome.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.').ToArray()).Trim();
        if (limpo.Length == 0) limpo = "arquivo";
        if (limpo.Length > 120) limpo = limpo[..120];
        return limpo + extensao;
    }
}
