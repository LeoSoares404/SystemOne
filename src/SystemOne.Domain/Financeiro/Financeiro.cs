using SystemOne.Domain.Comum;
using SystemOne.Domain.Vendas;

namespace SystemOne.Domain.Financeiro;

public enum TipoLancamento
{
    /// <summary>Dinheiro que entra (cliente, financeira, retorno...).</summary>
    Receber = 1,

    /// <summary>Dinheiro que sai (comissão, despesas, repasse, contas da loja...).</summary>
    Pagar = 2
}

public enum CategoriaLancamento
{
    // ----- Receitas
    VendaVeiculo = 1,
    Financiamento = 2,
    RetornoFinanceira = 3,
    OutrasReceitas = 19,

    // ----- Despesas ligadas a carros e vendas
    Comissao = 20,
    DespesaVeiculo = 21,
    DespesaVenda = 22,
    RepasseConsignado = 23,
    CompraVeiculo = 24,

    // ----- Despesas da loja
    Salarios = 40,
    Aluguel = 41,
    EnergiaAgua = 42,
    TelefoneInternet = 43,
    Impostos = 44,
    Marketing = 45,
    Manutencao = 46,
    Sistemas = 47,
    Outros = 99
}

/// <summary>De onde a conta veio. "Manual" a loja lança; as outras o sistema cria e mantém sozinho.</summary>
public enum OrigemLancamento
{
    Manual = 1,
    VendaPagamento = 2,
    VendaRetorno = 3,
    VendaComissao = 4,
    VendaDespesa = 5,
    VendaRepasseConsignado = 6,
    VeiculoDespesa = 7
}

public enum TipoContaFinanceira
{
    Caixa = 1,
    Banco = 2,
    Outra = 9
}

/// <summary>Onde o dinheiro fica: o caixa da loja, a conta no Bradesco...</summary>
public class ContaFinanceira : EntidadeDaLoja
{
    public required string Nome { get; set; }
    public TipoContaFinanceira Tipo { get; set; } = TipoContaFinanceira.Banco;

    /// <summary>Saldo no dia em que a loja começou a usar o sistema.</summary>
    public decimal SaldoInicial { get; set; }

    /// <summary>Empresa (CNPJ) dona do caixa/banco. O financeiro de cada empresa é separado.</summary>
    public Guid? EmpresaId { get; set; }

    /// <summary>Usada quando algo é marcado como pago sem escolher conta (ex.: "Recebido" na tela da venda).</summary>
    public bool Padrao { get; set; }

    public bool Ativa { get; set; } = true;
}

/// <summary>Uma conta a pagar ou a receber.</summary>
public class Lancamento : EntidadeDaLoja
{
    /// <summary>Empresa (CNPJ) da conta. Conta de veículo/venda: a empresa do carro.</summary>
    public Guid? EmpresaId { get; set; }

    public TipoLancamento Tipo { get; set; }
    public CategoriaLancamento Categoria { get; set; } = CategoriaLancamento.Outros;
    public required string Descricao { get; set; }

    /// <summary>De quem recebe / para quem paga (cliente, financeira, vendedor, fornecedor...).</summary>
    public string? Favorecido { get; set; }

    public decimal Valor { get; set; }
    public DateOnly Vencimento { get; set; }

    public bool Pago { get; set; }
    public DateOnly? DataPagamento { get; set; }

    /// <summary>Quanto saiu/entrou de fato (com juros ou desconto). Nulo = o próprio valor.</summary>
    public decimal? ValorPago { get; set; }
    public Guid? ContaFinanceiraId { get; set; }
    public FormaPagamento? Forma { get; set; }

    public string? Observacao { get; set; }

    // ----- Origem (contas automáticas)
    public OrigemLancamento Origem { get; set; } = OrigemLancamento.Manual;

    /// <summary>Id do item que gerou a conta (pagamento da venda, despesa...).</summary>
    public Guid? OrigemId { get; set; }
    public Guid? VendaId { get; set; }
    public Guid? VeiculoId { get; set; }

    public bool Automatico => Origem != OrigemLancamento.Manual;

    /// <summary>Valor que mexe no saldo: o pago, se informado; senão o da conta.</summary>
    public decimal ValorEfetivo => ValorPago ?? Valor;

    public bool Vencido(DateOnly hoje) => !Pago && Vencimento < hoje;

    public void Baixar(DateOnly data, decimal? valorPago, Guid? contaId, FormaPagamento? forma)
    {
        Pago = true;
        DataPagamento = data;
        ValorPago = valorPago is { } v && v != Valor ? Math.Round(v, 2) : null;
        ContaFinanceiraId = contaId;
        Forma = forma ?? Forma;
    }

    public void Estornar()
    {
        Pago = false;
        DataPagamento = null;
        ValorPago = null;
        ContaFinanceiraId = null;
    }
}

public static class Saldos
{
    /// <summary>Saldo da conta = inicial + o que entrou − o que saiu (só o que foi pago).</summary>
    public static decimal Calcular(ContaFinanceira conta, IEnumerable<Lancamento> lancamentos) =>
        conta.SaldoInicial + lancamentos
            .Where(l => !l.Excluido && l.Pago && l.ContaFinanceiraId == conta.Id)
            .Sum(l => l.Tipo == TipoLancamento.Receber ? l.ValorEfetivo : -l.ValorEfetivo);

    /// <summary>Divide um valor em parcelas; os centavos que sobram vão na última.</summary>
    public static IReadOnlyList<decimal> Parcelar(decimal total, int quantidade)
    {
        if (quantidade < 1) throw new ArgumentOutOfRangeException(nameof(quantidade));
        var parcela = Math.Floor(total / quantidade * 100m) / 100m;
        return Enumerable.Range(0, quantidade)
            .Select(i => i == quantidade - 1 ? total - parcela * (quantidade - 1) : parcela)
            .ToList();
    }

    /// <summary>Repasse do consignado: venda − % da loja − despesas que eram do dono.</summary>
    public static decimal RepasseConsignado(decimal valorVenda, decimal? comissaoLojaPercentual, decimal despesasDoProprietario) =>
        Math.Round(valorVenda - valorVenda * (comissaoLojaPercentual ?? 0) / 100m - despesasDoProprietario, 2);
}
