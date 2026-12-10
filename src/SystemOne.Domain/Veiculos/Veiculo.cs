using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Veiculos;

public class Veiculo : EntidadeDaLoja
{
    // ===== Entrada =====
    public OperacaoVeiculo Operacao { get; set; } = OperacaoVeiculo.Proprio;
    public StatusVeiculo Status { get; set; } = StatusVeiculo.Disponivel;
    public TipoVeiculo Tipo { get; set; } = TipoVeiculo.Automovel;

    // ===== Identificação =====
    public required string Marca { get; set; }

    /// <summary>Descrição completa do modelo, ex.: "ONIX HATCH LT 1.0 8V FlexPower 5p Mec."</summary>
    public required string Modelo { get; set; }

    public int AnoFabricacao { get; set; }
    public int AnoModelo { get; set; }
    public Combustivel? Combustivel { get; set; }
    public Cambio? Cambio { get; set; }
    public string? Carroceria { get; set; }
    public string? Cor { get; set; }
    public int? Portas { get; set; }
    public int? Km { get; set; }
    public string? Potencia { get; set; }
    public string? Cilindradas { get; set; }
    public string? NumeroMotor { get; set; }

    /// <summary>Sempre em maiúsculas e sem hífen, ex.: "ABC1D23".</summary>
    public string? Placa { get; set; }

    /// <summary>Empresa (CNPJ) dona do carro. O estoque é da loja toda; as contas do carro vão para esta empresa.</summary>
    public Guid? EmpresaId { get; set; }
    public string? Chassi { get; set; }
    public string? Renavam { get; set; }
    public string? NumeroCrv { get; set; }
    public string? CodigoSegurancaCrv { get; set; }

    // ===== FIPE =====
    public string? FipeCodigo { get; set; }
    public decimal? ValorFipe { get; set; }

    /// <summary>Mês de referência da tabela, ex.: "dezembro de 2026".</summary>
    public string? FipeReferencia { get; set; }

    // ===== Valores =====
    public decimal? PrecoCompra { get; set; }

    /// <summary>Preço anunciado para venda sem carro na troca.</summary>
    public decimal? PrecoVenda { get; set; }

    /// <summary>Preço quando o cliente dá um carro na troca (normalmente maior).</summary>
    public decimal? PrecoVendaComTroca { get; set; }

    /// <summary>Só para consignado: % que a loja recebe sobre a venda.</summary>
    public decimal? ComissaoLojaPercentual { get; set; }

    // ===== Datas =====
    // DateOnly = só a data, sem hora e sem fuso horário (vira "date" no PostgreSQL).
    public DateOnly DataEntrada { get; set; }
    public DateOnly? DataNegociacao { get; set; }
    public DateOnly? DataVenda { get; set; }

    // ===== IPVA / Licenciamento =====
    public int? IpvaAno { get; set; }
    public decimal? IpvaValor { get; set; }
    public decimal? LicenciamentoValor { get; set; }
    public bool IpvaPago { get; set; }

    // ===== Documentação =====
    public string? ProprietarioAnteriorNome { get; set; }
    public bool DocumentoEmOutroNome { get; set; }
    public bool DocumentoTransferidoParaLoja { get; set; }

    // ===== Opcionais e características =====
    /// <summary>Lista livre: "Ar-condicionado", "Direção elétrica", "Multimídia"...</summary>
    public List<string> Opcionais { get; set; } = [];

    public bool UnicoDono { get; set; }
    public bool Blindado { get; set; }
    public bool Alienado { get; set; }
    public bool GarantiaFabrica { get; set; }
    public bool RevisoesEmConcessionaria { get; set; }
    public bool Adaptado { get; set; }

    // ===== Localização e observações =====
    public string? Localizacao { get; set; }
    public string? ObservacaoAnuncio { get; set; }
    public string? ObservacaoInterna { get; set; }
    public string? ObservacaoDocumentacao { get; set; }
    public string? ObservacaoCompra { get; set; }

    // ===== Relacionamentos =====
    public List<VeiculoDespesa> Despesas { get; set; } = [];
    public List<VeiculoHistorico> Historico { get; set; } = [];
    public List<VeiculoArquivo> Arquivos { get; set; } = [];

    // ===== Regras =====

    /// <summary>"Ano/Modelo" no formato usado nas lojas, ex.: "21/22".</summary>
    public string AnoFormatado => $"{AnoFabricacao % 100:00}/{AnoModelo % 100:00}";

    /// <summary>Despesas que a loja paga (entram no custo do carro).</summary>
    public decimal TotalDespesasLoja =>
        Despesas.Where(d => !d.Excluido && d.Pagador == PagadorDespesa.Loja).Sum(d => d.Valor);

    public decimal TotalDespesasProprietario =>
        Despesas.Where(d => !d.Excluido && d.Pagador == PagadorDespesa.Proprietario).Sum(d => d.Valor);

    /// <summary>
    /// Quanto o carro custou de verdade para a loja.
    /// Próprio: compra + despesas da loja. Consignado: só as despesas da loja (o carro não é dela).
    /// </summary>
    public decimal CustoTotal =>
        (Operacao == OperacaoVeiculo.Proprio ? PrecoCompra ?? 0 : 0) + TotalDespesasLoja;

    /// <summary>Lucro previsto se vender pelo preço anunciado.</summary>
    public decimal? LucroPrevisto
    {
        get
        {
            if (PrecoVenda is not { } venda) return null;

            if (Operacao == OperacaoVeiculo.Consignado)
                return venda * (ComissaoLojaPercentual ?? 0) / 100m - TotalDespesasLoja;

            return PrecoCompra is null ? null : venda - CustoTotal;
        }
    }

    /// <summary>Margem sobre o preço de venda, em %.</summary>
    public decimal? MargemPercentual =>
        LucroPrevisto is { } lucro && PrecoVenda is > 0 ? Math.Round(lucro / PrecoVenda.Value * 100m, 2) : null;

    /// <summary>
    /// Preço para ganhar a margem desejada sobre o custo (compra + despesas da loja),
    /// arredondado para cima nos R$ 100. Só para carro próprio com preço de compra.
    /// </summary>
    public static decimal? PrecoSugerido(OperacaoVeiculo operacao, decimal? precoCompra, decimal custoTotal, decimal margemPercentual)
    {
        if (operacao != OperacaoVeiculo.Proprio || precoCompra is null || custoTotal <= 0) return null;
        var preco = custoTotal * (1 + margemPercentual / 100m);
        return Math.Ceiling(preco / 100m) * 100m;
    }

    public int DiasEmEstoque(DateOnly hoje)
    {
        var fim = DataVenda ?? hoje;
        return Math.Max(0, fim.DayNumber - DataEntrada.DayNumber);
    }

    /// <summary>Padroniza placa/chassi antes de salvar.</summary>
    public void Normalizar()
    {
        Placa = NormalizarCodigo(Placa);
        Chassi = NormalizarCodigo(Chassi);
        Renavam = string.IsNullOrWhiteSpace(Renavam) ? null : new string(Renavam.Where(char.IsDigit).ToArray());
        Marca = Marca.Trim().ToUpperInvariant();
        Modelo = Modelo.Trim();
        Opcionais = Opcionais
            .Select(o => o.Trim())
            .Where(o => o.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? NormalizarCodigo(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        return new string(valor.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
    }
}
