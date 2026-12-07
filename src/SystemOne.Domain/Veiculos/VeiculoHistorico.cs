using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Veiculos;

/// <summary>
/// Registro automático de tudo que aconteceu com o veículo
/// ("Preço de venda alterado de R$ 45.900,00 para R$ 44.900,00").
/// Ninguém digita: o sistema grava sozinho.
/// </summary>
public class VeiculoHistorico : EntidadeDaLoja
{
    public Guid VeiculoId { get; set; }
    public DateTime Data { get; set; }
    public required string Descricao { get; set; }
    public Guid? UsuarioId { get; set; }

    /// <summary>Guardado como texto para o histórico não mudar se o usuário for renomeado.</summary>
    public string? UsuarioNome { get; set; }
}
