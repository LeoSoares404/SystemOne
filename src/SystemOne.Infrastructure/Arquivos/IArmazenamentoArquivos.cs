namespace SystemOne.Infrastructure.Arquivos;

/// <summary>
/// Onde o conteúdo dos arquivos fica guardado.
/// Hoje: pasta local (ArmazenamentoLocal). Em produção: storage na nuvem (S3, R2, Azure Blob),
/// bastando criar outra implementação desta interface, sem mexer no resto do sistema.
/// </summary>
public interface IArmazenamentoArquivos
{
    Task SalvarAsync(string caminho, Stream conteudo, CancellationToken ct = default);

    /// <summary>Abre o arquivo para leitura. Null se não existir.</summary>
    Task<Stream?> AbrirAsync(string caminho, CancellationToken ct = default);
}
