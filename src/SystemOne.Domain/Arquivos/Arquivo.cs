using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Arquivos;

/// <summary>
/// Um arquivo enviado ao sistema (PDF, foto...). Guarda só as INFORMAÇÕES do arquivo:
/// o conteúdo fica no armazenamento (pasta local no desenvolvimento, storage na nuvem em produção).
///
/// Quem usa o arquivo aponta para ele por uma tabela de vínculo
/// (VeiculoArquivo, e depois ClienteDocumento, VendaArquivo...). Decisão B2 do DECISOES.md.
/// </summary>
public class Arquivo : EntidadeDaLoja
{
    /// <summary>Nome com que o arquivo foi enviado, ex.: "crlv-gol.pdf".</summary>
    public required string NomeOriginal { get; set; }

    /// <summary>Onde está no armazenamento. Gerado pelo sistema, nunca vem do usuário.</summary>
    public required string Caminho { get; set; }

    /// <summary>Tipo detectado pelo conteúdo, ex.: "application/pdf", "image/jpeg".</summary>
    public required string TipoConteudo { get; set; }

    public long TamanhoBytes { get; set; }

    public Guid? EnviadoPorUsuarioId { get; set; }
    public string? EnviadoPorNome { get; set; }
}
