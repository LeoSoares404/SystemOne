namespace SystemOne.Infrastructure.Arquivos;

/// <summary>
/// Guarda os arquivos numa pasta do computador/servidor. Usado no desenvolvimento.
/// Os caminhos são sempre gerados pelo sistema (loja/ano/mês/guid.ext), nunca vêm do usuário,
/// e mesmo assim conferimos que não escapam da pasta raiz.
/// </summary>
public class ArmazenamentoLocal : IArmazenamentoArquivos
{
    private readonly string _raiz;

    public ArmazenamentoLocal(string pastaRaiz)
    {
        _raiz = Path.GetFullPath(pastaRaiz);
        Directory.CreateDirectory(_raiz);
    }

    public async Task SalvarAsync(string caminho, Stream conteudo, CancellationToken ct = default)
    {
        var completo = Resolver(caminho);
        Directory.CreateDirectory(Path.GetDirectoryName(completo)!);

        await using var destino = new FileStream(completo, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await conteudo.CopyToAsync(destino, ct);
    }

    public Task<Stream?> AbrirAsync(string caminho, CancellationToken ct = default)
    {
        var completo = Resolver(caminho);
        Stream? stream = File.Exists(completo)
            ? new FileStream(completo, FileMode.Open, FileAccess.Read, FileShare.Read)
            : null;
        return Task.FromResult(stream);
    }

    private string Resolver(string caminho)
    {
        var completo = Path.GetFullPath(Path.Combine(_raiz, caminho));
        if (!completo.StartsWith(_raiz + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Caminho de arquivo inválido.");
        return completo;
    }
}
