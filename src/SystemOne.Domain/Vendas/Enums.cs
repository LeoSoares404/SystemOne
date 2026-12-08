namespace SystemOne.Domain.Vendas;

public enum StatusVenda
{
    /// <summary>Conversando com o cliente; o carro já sai da vitrine (aparece "Em negociação").</summary>
    EmNegociacao = 1,

    /// <summary>Cliente deu sinal: o carro fica reservado para ele.</summary>
    Reservada = 2,

    /// <summary>Carro entregue. Veículo vira "Vendido" e os carros da troca entram no estoque.</summary>
    Concluida = 3,

    Cancelada = 4
}

public enum FormaPagamento
{
    Dinheiro = 1,
    Pix = 2,
    Transferencia = 3,
    CartaoDebito = 4,
    CartaoCredito = 5,
    Financiamento = 6,
    Boleto = 7,
    Cheque = 8,
    Deposito = 9,

    /// <summary>A própria loja parcela para o cliente.</summary>
    NotaPromissoria = 10,
    Outro = 99
}

public enum TipoDespesaVenda
{
    Transferencia = 1,
    Ipva = 2,
    Licenciamento = 3,
    Vistoria = 4,
    Despachante = 5,
    Multas = 6,
    Outros = 99
}

/// <summary>Quem paga a despesa da venda.</summary>
public enum PagadorDespesaVenda
{
    /// <summary>A loja paga: reduz o lucro da venda.</summary>
    Loja = 1,

    /// <summary>O cliente paga: soma no total que ele deve.</summary>
    Cliente = 2
}
