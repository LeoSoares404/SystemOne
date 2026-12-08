using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Contratos;

public enum TipoContrato
{
    /// <summary>Loja vende para o cliente.</summary>
    Venda = 1,

    /// <summary>Loja compra do particular (inclui carro recebido na troca).</summary>
    Compra = 2
}

/// <summary>
/// Texto do contrato da loja. Os dados (partes, veículo, valores, pagamento) o sistema preenche;
/// aqui fica só o que a loja escreve: título, abertura, cláusulas e fechamento.
/// Se a loja não salvou um modelo, vale o padrão de <see cref="ModelosPadrao"/>.
/// </summary>
public class ModeloContrato : EntidadeDaLoja
{
    public TipoContrato Tipo { get; set; }
    public required string Titulo { get; set; }
    public string? Abertura { get; set; }

    /// <summary>Uma cláusula por item, na ordem. A numeração ("Cláusula Primeira") é automática.</summary>
    public List<string> Clausulas { get; set; } = [];

    public string? Fechamento { get; set; }

    /// <summary>Imprime duas linhas de assinatura para testemunhas.</summary>
    public bool Testemunhas { get; set; }
}

public static class ModelosPadrao
{
    public static ModeloContrato Para(TipoContrato tipo) => tipo switch
    {
        TipoContrato.Venda => Venda(),
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), "Modelo ainda não disponível.")
    };

    /// <summary>Baseado no contrato que a Castelo usa hoje.</summary>
    public static ModeloContrato Venda() => new()
    {
        Tipo = TipoContrato.Venda,
        Titulo = "Contrato de compra e venda de veículo",
        Abertura = "Pelo presente instrumento de contrato de compra e venda de veículo, firmado pelas partes acima qualificadas, " +
                   "aqui denominadas simplesmente VENDEDOR e COMPRADOR, é justo e contratado o seguinte:",
        Clausulas =
        [
            "O VENDEDOR vende e transfere ao COMPRADOR a propriedade do bem objeto do presente, pelo preço certo e ajustado entre as partes acima indicado. " +
            "O COMPRADOR declara neste ato que examinou criteriosamente o veículo acima indicado em todos os seus itens e componentes, verificando o motor, " +
            "lataria e o estado geral do mesmo, razão pela qual o adquire no estado em que se apresenta.",
            "O VENDEDOR estará isento de responder administrativa, civil ou penalmente por qualquer evento ocorrido a partir da data da assinatura do presente " +
            "contrato, sendo que responde por todos aqueles anteriores.",
            "O VENDEDOR e o COMPRADOR se obrigam a entregar os referidos bens livres de quaisquer ônus, principalmente com respeito a multas que ainda não " +
            "tenham sido cadastradas ou notificadas.",
            "As despesas com a transferência da propriedade e com financiamento são de responsabilidade exclusiva do COMPRADOR.",
            "O VENDEDOR se responsabiliza pelo bom estado e perfeito funcionamento do câmbio e do motor do veículo pelo prazo de 03 (três) meses ou " +
            "5.000 (cinco mil) quilômetros rodados, o que ocorrer primeiro.",
            "O VENDEDOR se responsabiliza pela entrega do veículo no local indicado pelo COMPRADOR, nas mesmas condições em que foi inspecionado pelo COMPRADOR.",
            "Enquanto durar o prazo em que o VENDEDOR se responsabiliza pelo perfeito funcionamento do veículo, o COMPRADOR deverá realizar as revisões " +
            "com a periodicidade indicada pelo fabricante.",
            "O VENDEDOR não se responsabilizará pelos danos causados no veículo por negligência do COMPRADOR, nem por problemas decorrentes da não " +
            "realização das revisões acertadas.",
            "Em caso de arrependimento por parte do VENDEDOR, este devolverá o sinal de negócio em dobro. Sendo o arrependimento por parte do COMPRADOR, " +
            "este perderá a favor do VENDEDOR o sinal de negócio, nos termos do art. 420 do Código Civil.",
            "Declaro que, previamente à aquisição do(s) veículo(s) supra referido(s), recebi clara e satisfatoriamente as informações sobre o valor dos " +
            "tributos incidentes na comercialização do(s) veículo(s) e da situação de regularidade do(s) mesmo(s), bem como sobre a inexistência de multas, " +
            "taxas, débitos de impostos (inclusive a periodicidade de incidência) ou quaisquer fatos conhecidos que limitem ou impeçam a circulação do " +
            "veículo. Igualmente me foi esclarecido sobre a não existência de registros conhecidos de furto ou de registro de gravame (alienação " +
            "fiduciária). Recebi o alerta de que as informações fornecidas sobre a regularidade poderão ser obtidas e confirmadas nos sítios eletrônicos " +
            "das autoridades policiais, de trânsito e fazendárias das unidades da Federação onde o veículo está registrado. A presente declaração tem como " +
            "finalidade o cumprimento do disposto na Lei 13.111/15, cujo texto tive ciência."
        ],
        Fechamento = "E por estarem assim acordados, firmam o presente em 2 (duas) vias de igual teor e forma, obrigando-se as partes por si, " +
                     "seus herdeiros e sucessores, elegendo o foro desta cidade para dirimir quaisquer dúvidas.",
        Testemunhas = false
    };
}
