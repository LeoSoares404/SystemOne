namespace SystemOne.Domain.Comum;

/// <summary>
/// Campos que TODA entidade do sistema tem.
/// O Id é um Guid versão 7: é único e impossível de adivinhar como um Guid comum,
/// mas é gerado em ordem de tempo, o que deixa os índices do banco mais rápidos.
/// </summary>
public abstract class EntidadeBase
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    /// <summary>Preenchido automaticamente pelo DbContext ao salvar (UTC).</summary>
    public DateTime CriadoEm { get; set; }

    /// <summary>Preenchido automaticamente pelo DbContext ao alterar (UTC).</summary>
    public DateTime? AtualizadoEm { get; set; }
}
