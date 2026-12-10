using System.ComponentModel.DataAnnotations;
using SystemOne.Domain.Funcionarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;

namespace SystemOne.Api.Vendas;

// ===================== ENTRADA =====================

public class NovaVendaForm
{
    [Required(ErrorMessage = "Escolha o veículo.")] public Guid? VeiculoId { get; set; }
    [Required(ErrorMessage = "Escolha o cliente.")] public Guid? ClienteId { get; set; }
}

public class VendaForm
{
    [Required(ErrorMessage = "Escolha o cliente.")] public Guid? ClienteId { get; set; }
    public Guid? VendedorId { get; set; }
    [Range(0, 9_999_999, ErrorMessage = "Comissão inválida.")] public decimal ComissaoValor { get; set; }
    [Range(0.01, 99_999_999, ErrorMessage = "Informe o valor da venda.")] public decimal ValorVenda { get; set; }
    public DateOnly? DataNegociacao { get; set; }
    public DateOnly? DataEntregaPrevista { get; set; }
    [MaxLength(60)] public string? Origem { get; set; }
    [MaxLength(2000)] public string? Observacoes { get; set; }
    [MaxLength(2000)] public string? ObservacaoInterna { get; set; }
}

public class DespesaVendaForm
{
    public TipoDespesaVenda Tipo { get; set; }
    [MaxLength(200)] public string? Descricao { get; set; }
    [Range(0.01, 9_999_999, ErrorMessage = "Informe o valor da despesa.")] public decimal Valor { get; set; }
    public PagadorDespesaVenda Pagador { get; set; } = PagadorDespesaVenda.Cliente;
}

public class PagamentoForm
{
    public FormaPagamento Forma { get; set; }
    public bool Sinal { get; set; }
    [Range(0.01, 99_999_999, ErrorMessage = "Informe o valor do pagamento.")] public decimal Valor { get; set; }
    [Required(ErrorMessage = "Informe a data do pagamento.")] public DateOnly? Vencimento { get; set; }
    public bool Pago { get; set; }
    public DateOnly? DataPagamento { get; set; }
    /// <summary>Cartão de crédito: em quantas vezes. Boleto, cheque e promissória: gera uma parcela por mês.</summary>
    [Range(1, 60, ErrorMessage = "Parcelas: de 1 a 60.")] public int? Parcelas { get; set; }
    [MaxLength(100)] public string? Financeira { get; set; }
    [Range(0, 20, ErrorMessage = "O retorno vai de 0% a 20% do valor financiado.")] public decimal? RetornoPercentual { get; set; }
    [MaxLength(300)] public string? Observacao { get; set; }
}

public class TrocaForm
{
    [Required(ErrorMessage = "Informe a marca do carro da troca.")][MaxLength(60)] public string Marca { get; set; } = "";
    [Required(ErrorMessage = "Informe o modelo do carro da troca.")][MaxLength(150)] public string Modelo { get; set; } = "";
    [Range(1950, 2100, ErrorMessage = "Ano de fabricação inválido.")] public int AnoFabricacao { get; set; }
    [Range(1950, 2101, ErrorMessage = "Ano do modelo inválido.")] public int AnoModelo { get; set; }
    public string? Placa { get; set; }
    [MaxLength(40)] public string? Cor { get; set; }
    [Range(0, 2_000_000, ErrorMessage = "Km inválido.")] public int? Km { get; set; }
    public string? Renavam { get; set; }
    public string? Chassi { get; set; }
    [Range(0.01, 99_999_999, ErrorMessage = "Informe quanto a loja vai pagar pelo carro.")] public decimal ValorAvaliado { get; set; }
    [Range(0, 99_999_999, ErrorMessage = "Saldo devedor inválido.")] public decimal? SaldoDevedor { get; set; }
    [MaxLength(300)] public string? Observacao { get; set; }
}

public class CancelarForm
{
    [Required(ErrorMessage = "Informe o motivo do cancelamento.")][MaxLength(500)] public string Motivo { get; set; } = "";
}

// ===================== SAÍDA =====================

public record VendaListaItem(
    Guid Id, int Numero, StatusVenda Status, DateOnly DataNegociacao, DateOnly? DataEntregaPrevista, DateOnly? DataConclusao,
    string Cliente, string Veiculo, string? Placa, string? Vendedor,
    decimal ValorVenda, decimal TotalCliente, decimal Falta, decimal? Lucro, string? EmpresaNome);

public record VendaListaResponse(IReadOnlyList<VendaListaItem> Itens, int Total);

public record VeiculoDaVenda(
    Guid Id, OperacaoVeiculo Operacao, StatusVeiculo Status, string Marca, string Modelo, string Ano, string? Placa,
    string? Cor, int? Km, decimal? PrecoVenda, decimal? PrecoVendaComTroca, decimal? ValorFipe,
    decimal? Custo, decimal? ComissaoLojaPercentual);

public record ClienteDaVenda(Guid Id, string Nome, string? CpfCnpj, string? Celular, string? Cidade, string? Uf);

public record DespesaVendaResponse(Guid Id, TipoDespesaVenda Tipo, string? Descricao, decimal Valor, PagadorDespesaVenda Pagador);

public record PagamentoResponse(
    Guid Id, FormaPagamento Forma, bool Sinal, decimal Valor, DateOnly Vencimento, bool Pago, DateOnly? DataPagamento,
    int? Parcelas, string? Financeira, decimal? RetornoPercentual, decimal? RetornoValor, string? Observacao);

public record TrocaResponse(
    Guid Id, string Marca, string Modelo, int AnoFabricacao, int AnoModelo, string Ano, string? Placa, string? Cor, int? Km,
    string? Renavam, string? Chassi, decimal ValorAvaliado, decimal? SaldoDevedor, string? Observacao, Guid? VeiculoGeradoId);

public record TotaisVenda(
    decimal ValorVenda, decimal DespesasCliente, decimal DespesasLoja, decimal TotalCliente,
    decimal Trocas, decimal Pagamentos, decimal Recebido, decimal Falta, decimal Retorno, decimal Comissao,
    decimal? Lucro);

public record VendaDetalhe(
    Guid Id, int Numero, StatusVenda Status,
    VeiculoDaVenda Veiculo, ClienteDaVenda Cliente,
    Guid? VendedorId, string? VendedorNome, decimal ComissaoValor, decimal ValorVenda,
    string? Origem, DateOnly DataNegociacao, DateOnly? DataReserva, DateOnly? DataEntregaPrevista, DateOnly? DataConclusao,
    DateOnly? DataCancelamento, string? MotivoCancelamento, string? Observacoes, string? ObservacaoInterna,
    IReadOnlyList<DespesaVendaResponse> Despesas, IReadOnlyList<PagamentoResponse> Pagamentos, IReadOnlyList<TrocaResponse> Trocas,
    TotaisVenda Totais,
    Guid? EmpresaId, string? EmpresaNome);

/// <summary>Funcionário que pode ser escolhido como vendedor, com a regra de comissão para sugerir o valor.</summary>
public record VendedorOpcao(Guid Id, string Nome, string? Cargo, TipoComissao TipoComissao, decimal? ValorComissao);
