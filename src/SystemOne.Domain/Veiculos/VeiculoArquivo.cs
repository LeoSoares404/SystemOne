using SystemOne.Domain.Arquivos;
using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Veiculos;

public enum TipoArquivoVeiculo
{
    /// <summary>Documento do veículo (CRLV / CRLV-e).</summary>
    Crlv = 1,

    /// <summary>CRV / ATPV-e (documento de transferência).</summary>
    Atpv = 2,

    LaudoVistoria = 3,
    NotaFiscal = 4,
    Procuracao = 5,
    Foto = 6,
    Outro = 99
}

/// <summary>Liga um arquivo a um veículo e diz o que ele é.</summary>
public class VeiculoArquivo : EntidadeDaLoja
{
    public Guid VeiculoId { get; set; }
    public Guid ArquivoId { get; set; }
    public Arquivo Arquivo { get; set; } = null!;

    public TipoArquivoVeiculo Tipo { get; set; } = TipoArquivoVeiculo.Outro;

    /// <summary>Opcional, ex.: "CRLV 2026".</summary>
    public string? Descricao { get; set; }
}
