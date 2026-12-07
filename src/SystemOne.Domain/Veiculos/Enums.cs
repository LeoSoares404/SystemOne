namespace SystemOne.Domain.Veiculos;

/// <summary>Como o veículo entrou na loja.</summary>
public enum OperacaoVeiculo
{
    /// <summary>Comprado pela loja (inclui carros recebidos na troca).</summary>
    Proprio = 1,

    /// <summary>Do proprietário; a loja vende e fica com uma comissão.</summary>
    Consignado = 2
}

public enum TipoVeiculo
{
    Automovel = 1,
    Motocicleta = 2,
    Caminhonete = 3,
    Caminhao = 4,
    Outro = 99
}

public enum StatusVeiculo
{
    /// <summary>No pátio, disponível para venda.</summary>
    Disponivel = 1,

    /// <summary>Em negociação / reservado para um cliente.</summary>
    Reservado = 2,

    Vendido = 3,

    /// <summary>Consignado devolvido ao proprietário.</summary>
    Devolvido = 4
}

public enum Combustivel
{
    Flex = 1,
    Gasolina = 2,
    Etanol = 3,
    Diesel = 4,
    Gnv = 5,
    Hibrido = 6,
    Eletrico = 7
}

public enum Cambio
{
    Manual = 1,
    Automatico = 2,
    Automatizado = 3,
    Cvt = 4
}

public enum CategoriaDespesa
{
    Mecanica = 1,
    Funilaria = 2,
    Pintura = 3,
    Pneus = 4,
    Documentacao = 5,
    Lavagem = 6,
    Vistoria = 7,
    Combustivel = 8,
    Outros = 99
}

/// <summary>Quem arca com a despesa do veículo.</summary>
public enum PagadorDespesa
{
    /// <summary>Entra no custo do carro e reduz o lucro da loja.</summary>
    Loja = 1,

    /// <summary>Descontada do proprietário (comum no consignado).</summary>
    Proprietario = 2
}
