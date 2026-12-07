using SystemOne.Domain.Arquivos;
using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Clientes;

/// <summary>
/// Documento do cliente (cópia do RG, CNH, comprovantes...).
/// Nunca é substituído: documento novo entra ao lado do antigo, formando o histórico.
/// </summary>
public class ClienteDocumento : EntidadeDaLoja
{
    public Guid ClienteId { get; set; }
    public Guid ArquivoId { get; set; }
    public Arquivo Arquivo { get; set; } = null!;
    public TipoDocumentoCliente Tipo { get; set; } = TipoDocumentoCliente.Outro;
    public string? Descricao { get; set; }
}
