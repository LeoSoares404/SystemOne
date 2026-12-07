using System.Text;
using SystemOne.Infrastructure.Arquivos;

namespace SystemOne.Tests;

public class ArmazenamentoLocalTests : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "systemone-testes-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_pasta)) Directory.Delete(_pasta, recursive: true);
    }

    [Fact]
    public async Task Salva_e_abre_o_mesmo_conteudo()
    {
        var armazenamento = new ArmazenamentoLocal(_pasta);
        await armazenamento.SalvarAsync("loja/2026/12/a.pdf", new MemoryStream(Encoding.UTF8.GetBytes("%PDF-teste")));

        await using var lido = await armazenamento.AbrirAsync("loja/2026/12/a.pdf");
        Assert.NotNull(lido);
        using var leitor = new StreamReader(lido!);
        Assert.Equal("%PDF-teste", await leitor.ReadToEndAsync());
    }

    [Fact]
    public async Task Arquivo_inexistente_retorna_null()
    {
        var armazenamento = new ArmazenamentoLocal(_pasta);
        Assert.Null(await armazenamento.AbrirAsync("nao/existe.pdf"));
    }

    [Theory]
    [InlineData("../fora.txt")]
    [InlineData("loja/../../fora.txt")]
    public async Task Nao_deixa_sair_da_pasta_raiz(string caminho)
    {
        var armazenamento = new ArmazenamentoLocal(_pasta);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            armazenamento.SalvarAsync(caminho, new MemoryStream([1, 2, 3])));
    }
}
