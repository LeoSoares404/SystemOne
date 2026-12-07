using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Veiculos;

/// <summary>
/// Gasto com um veículo (funilaria, mecânica, documentação...).
/// Mais tarde, cada despesa da loja também vai gerar uma conta a pagar no financeiro.
/// </summary>
public class VeiculoDespesa : EntidadeDaLoja
{
    public Guid VeiculoId { get; set; }
    public DateOnly Data { get; set; }
    public CategoriaDespesa Categoria { get; set; }
    public required string Descricao { get; set; }
    public decimal Valor { get; set; }
    public PagadorDespesa Pagador { get; set; } = PagadorDespesa.Loja;
}
