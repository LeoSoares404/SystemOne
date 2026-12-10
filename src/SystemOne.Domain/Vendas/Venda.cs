using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Vendas;

/// <summary>
/// Uma negociação de venda de veículo. Nasce "Em negociação", pode virar "Reservada" (com sinal)
/// e termina "Concluída" (carro entregue) ou "Cancelada".
/// </summary>
public class Venda : EntidadeDaLoja
{
    /// <summary>Número sequencial por loja (nº 1, 2, 3...), o que aparece no contrato.</summary>
    public int Numero { get; set; }
    public StatusVenda Status { get; set; } = StatusVenda.EmNegociacao;

    public Guid VeiculoId { get; set; }
    public Guid ClienteId { get; set; }

    /// <summary>Empresa (CNPJ) que vende: sempre a empresa do carro. Sai no contrato e leva as contas.</summary>
    public Guid? EmpresaId { get; set; }

    /// <summary>Quem vendeu (funcionário que recebe comissão). Opcional: o dono pode vender sem comissão.</summary>
    public Guid? VendedorId { get; set; }

    /// <summary>Comissão combinada NESTA venda. Fica gravada: mudar a regra do vendedor depois não altera vendas antigas.</summary>
    public decimal ComissaoValor { get; set; }

    /// <summary>Preço do carro nesta venda (sem as despesas).</summary>
    public decimal ValorVenda { get; set; }

    /// <summary>De onde veio o cliente: Instagram, OLX, indicação, passou na frente da loja...</summary>
    public string? Origem { get; set; }

    public DateOnly DataNegociacao { get; set; }
    public DateOnly? DataReserva { get; set; }

    /// <summary>Data combinada para entregar o carro (e normalmente receber o restante).</summary>
    public DateOnly? DataEntregaPrevista { get; set; }
    public DateOnly? DataConclusao { get; set; }
    public DateOnly? DataCancelamento { get; set; }
    public string? MotivoCancelamento { get; set; }

    /// <summary>Sai no contrato, no campo "Observações".</summary>
    public string? Observacoes { get; set; }

    /// <summary>Só a loja vê.</summary>
    public string? ObservacaoInterna { get; set; }

    public List<VendaDespesa> Despesas { get; set; } = [];
    public List<VendaPagamento> Pagamentos { get; set; } = [];
    public List<VendaTroca> Trocas { get; set; } = [];

    // ===================== CONTAS =====================

    public bool Aberta => Status is StatusVenda.EmNegociacao or StatusVenda.Reservada;

    private IEnumerable<VendaDespesa> DespesasAtivas => Despesas.Where(d => !d.Excluido);
    private IEnumerable<VendaPagamento> PagamentosAtivos => Pagamentos.Where(p => !p.Excluido);
    private IEnumerable<VendaTroca> TrocasAtivas => Trocas.Where(t => !t.Excluido);

    public decimal TotalDespesasCliente =>
        DespesasAtivas.Where(d => d.Pagador == PagadorDespesaVenda.Cliente).Sum(d => d.Valor);

    public decimal TotalDespesasLoja =>
        DespesasAtivas.Where(d => d.Pagador == PagadorDespesaVenda.Loja).Sum(d => d.Valor);

    /// <summary>O que o cliente tem que pagar no total: carro + despesas que ficaram com ele.</summary>
    public decimal TotalCliente => ValorVenda + TotalDespesasCliente;

    public decimal TotalTrocas => TrocasAtivas.Sum(t => t.ValorAvaliado);
    public decimal TotalPagamentos => PagamentosAtivos.Sum(p => p.Valor);
    public decimal TotalRecebido => PagamentosAtivos.Where(p => p.Pago).Sum(p => p.Valor) + TotalTrocas;

    /// <summary>Quanto ainda falta combinar (positivo) ou quanto passou (negativo).</summary>
    public decimal Falta => TotalCliente - TotalTrocas - TotalPagamentos;

    /// <summary>Retorno que a financeira paga para a loja.</summary>
    public decimal TotalRetorno => PagamentosAtivos.Sum(p => p.RetornoValor ?? 0);

    /// <summary>Tem algum valor já recebido (sinal)? É o que permite reservar.</summary>
    public bool TemSinalPago => PagamentosAtivos.Any(p => p.Pago);

    /// <summary>
    /// Lucro da loja nesta venda.
    /// <paramref name="ganhoBrutoDoCarro"/>: próprio = venda − custo; consignado = % da loja − despesas da loja com o carro.
    /// </summary>
    public decimal Lucro(decimal ganhoBrutoDoCarro) => ganhoBrutoDoCarro - TotalDespesasLoja - ComissaoValor + TotalRetorno;

    public void Normalizar()
    {
        Observacoes = string.IsNullOrWhiteSpace(Observacoes) ? null : Observacoes.Trim();
        ObservacaoInterna = string.IsNullOrWhiteSpace(ObservacaoInterna) ? null : ObservacaoInterna.Trim();
        Origem = string.IsNullOrWhiteSpace(Origem) ? null : Origem.Trim();
    }
}

/// <summary>Despesa ligada à venda (transferência, IPVA, licenciamento...), paga pela loja ou pelo cliente.</summary>
public class VendaDespesa : EntidadeDaLoja
{
    public Guid VendaId { get; set; }
    public TipoDespesaVenda Tipo { get; set; }
    public string? Descricao { get; set; }
    public decimal Valor { get; set; }
    public PagadorDespesaVenda Pagador { get; set; } = PagadorDespesaVenda.Cliente;
}

/// <summary>
/// Uma parte do pagamento: sinal, restante na entrega, financiamento...
/// (carro na troca fica em <see cref="VendaTroca"/>).
/// </summary>
public class VendaPagamento : EntidadeDaLoja
{
    public Guid VendaId { get; set; }
    public FormaPagamento Forma { get; set; }

    /// <summary>Marca o sinal (sai como "sinal" no contrato).</summary>
    public bool Sinal { get; set; }

    public decimal Valor { get; set; }

    /// <summary>Data combinada para o pagamento.</summary>
    public DateOnly Vencimento { get; set; }

    public bool Pago { get; set; }
    public DateOnly? DataPagamento { get; set; }

    /// <summary>Cartão de crédito: em quantas vezes (a operadora paga a loja; para a loja é um recebimento só).</summary>
    public int? Parcelas { get; set; }

    /// <summary>Financiamento: nome da financeira/banco.</summary>
    public string? Financeira { get; set; }

    /// <summary>Financiamento: % de retorno que a financeira paga à loja sobre o valor financiado.</summary>
    public decimal? RetornoPercentual { get; set; }

    /// <summary>Retorno bruto em R$ (valor × %). Os impostos sobre ele são tratados no financeiro.</summary>
    public decimal? RetornoValor { get; set; }

    public string? Observacao { get; set; }
}

/// <summary>
/// Carro que o cliente dá como parte do pagamento.
/// Fica aqui até a venda ser concluída; aí vira um veículo do estoque (próprio, disponível).
/// </summary>
public class VendaTroca : EntidadeDaLoja
{
    public Guid VendaId { get; set; }
    public required string Marca { get; set; }
    public required string Modelo { get; set; }
    public int AnoFabricacao { get; set; }
    public int AnoModelo { get; set; }
    public string? Placa { get; set; }
    public string? Cor { get; set; }
    public int? Km { get; set; }
    public string? Renavam { get; set; }
    public string? Chassi { get; set; }

    /// <summary>Quanto a loja deu pelo carro (abate do que o cliente deve e vira o preço de compra no estoque).</summary>
    public decimal ValorAvaliado { get; set; }

    /// <summary>Se o carro tem financiamento a quitar, quanto falta (informativo para o contrato).</summary>
    public decimal? SaldoDevedor { get; set; }

    public string? Observacao { get; set; }

    /// <summary>Veículo criado no estoque quando a venda foi concluída.</summary>
    public Guid? VeiculoGeradoId { get; set; }

    public string AnoFormatado => $"{AnoFabricacao % 100:00}/{AnoModelo % 100:00}";
}
