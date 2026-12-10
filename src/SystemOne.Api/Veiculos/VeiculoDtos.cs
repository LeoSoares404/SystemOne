using System.ComponentModel.DataAnnotations;
using SystemOne.Domain.Veiculos;

namespace SystemOne.Api.Veiculos;

/// <summary>Dados que o formulário envia ao criar ou editar um veículo.</summary>
public class VeiculoForm
{
    // A situação (disponível, em negociação, vendido) NÃO é editada no cadastro:
    // ela muda pelo fluxo de negociação/venda.
    public OperacaoVeiculo Operacao { get; set; } = OperacaoVeiculo.Proprio;

    /// <summary>Empresa (CNPJ) dona do carro. Vazio no cadastro novo: a escolhida no topo (ou a principal).</summary>
    public Guid? EmpresaId { get; set; }
    public TipoVeiculo Tipo { get; set; } = TipoVeiculo.Automovel;

    [Required(ErrorMessage = "Informe a marca.")]
    [MaxLength(60)]
    public string Marca { get; set; } = "";

    [Required(ErrorMessage = "Informe o modelo.")]
    [MaxLength(150)]
    public string Modelo { get; set; } = "";

    [Range(1950, 2100, ErrorMessage = "Ano de fabricação inválido.")]
    public int AnoFabricacao { get; set; }

    [Range(1950, 2100, ErrorMessage = "Ano do modelo inválido.")]
    public int AnoModelo { get; set; }

    public Combustivel? Combustivel { get; set; }
    public Cambio? Cambio { get; set; }
    [MaxLength(40)] public string? Carroceria { get; set; }
    [MaxLength(40)] public string? Cor { get; set; }
    [Range(0, 9)] public int? Portas { get; set; }
    [Range(0, 9_999_999, ErrorMessage = "Km inválido.")] public int? Km { get; set; }
    [MaxLength(20)] public string? Potencia { get; set; }
    [MaxLength(20)] public string? Cilindradas { get; set; }
    [MaxLength(40)] public string? NumeroMotor { get; set; }

    public string? Placa { get; set; }
    public string? Chassi { get; set; }
    public string? Renavam { get; set; }
    [MaxLength(20)] public string? NumeroCrv { get; set; }
    [MaxLength(20)] public string? CodigoSegurancaCrv { get; set; }

    [MaxLength(10)] public string? FipeCodigo { get; set; }
    [Range(0, 99_999_999)] public decimal? ValorFipe { get; set; }
    [MaxLength(40)] public string? FipeReferencia { get; set; }

    [Range(0, 99_999_999, ErrorMessage = "Preço de compra inválido.")] public decimal? PrecoCompra { get; set; }
    [Range(0, 99_999_999, ErrorMessage = "Preço de venda inválido.")] public decimal? PrecoVenda { get; set; }
    [Range(0, 99_999_999, ErrorMessage = "Preço com troca inválido.")] public decimal? PrecoVendaComTroca { get; set; }
    [Range(0, 100, ErrorMessage = "A comissão da loja deve ficar entre 0% e 100%.")] public decimal? ComissaoLojaPercentual { get; set; }

    public DateOnly? DataEntrada { get; set; }

    [Range(1950, 2100)] public int? IpvaAno { get; set; }
    [Range(0, 9_999_999)] public decimal? IpvaValor { get; set; }
    [Range(0, 9_999_999)] public decimal? LicenciamentoValor { get; set; }
    public bool IpvaPago { get; set; }

    [MaxLength(150)] public string? ProprietarioAnteriorNome { get; set; }
    public bool DocumentoEmOutroNome { get; set; }
    public bool DocumentoTransferidoParaLoja { get; set; }

    public List<string> Opcionais { get; set; } = [];
    public bool UnicoDono { get; set; }
    public bool Blindado { get; set; }
    public bool Alienado { get; set; }
    public bool GarantiaFabrica { get; set; }
    public bool RevisoesEmConcessionaria { get; set; }
    public bool Adaptado { get; set; }

    [MaxLength(80)] public string? Localizacao { get; set; }
    [MaxLength(4000)] public string? ObservacaoAnuncio { get; set; }
    [MaxLength(4000)] public string? ObservacaoInterna { get; set; }
    [MaxLength(4000)] public string? ObservacaoDocumentacao { get; set; }
    [MaxLength(4000)] public string? ObservacaoCompra { get; set; }
}

public class DespesaForm
{
    public DateOnly? Data { get; set; }
    public CategoriaDespesa Categoria { get; set; } = CategoriaDespesa.Outros;

    [Required(ErrorMessage = "Descreva a despesa.")]
    [MaxLength(200)]
    public string Descricao { get; set; } = "";

    [Range(0.01, 9_999_999, ErrorMessage = "O valor da despesa deve ser maior que zero.")]
    public decimal Valor { get; set; }

    public PagadorDespesa Pagador { get; set; } = PagadorDespesa.Loja;
}

public record VeiculoListaItem(
    Guid Id,
    OperacaoVeiculo Operacao,
    StatusVeiculo Status,
    TipoVeiculo Tipo,
    string Marca,
    string Modelo,
    string AnoFormatado,
    string? Placa,
    string? Cor,
    int? Km,
    decimal? PrecoVenda,
    decimal? CustoTotal,      // null = usuário sem permissão "ver custo e lucro"
    decimal? LucroPrevisto,
    int DiasEmEstoque,
    DateOnly DataEntrada,
    decimal? ValorFipe,
    decimal? PrecoSugerido,   // custo + margem da loja; null sem permissão de custo ou sem preço de compra
    Guid? EmpresaId,
    string? EmpresaNome);

public record VeiculoListaResponse(
    List<VeiculoListaItem> Itens,
    int Quantidade,
    decimal SomaPrecoVenda,
    decimal? SomaCusto,
    decimal? MargemDesejadaPercentual);

public record DespesaResponse(
    Guid Id, DateOnly Data, CategoriaDespesa Categoria, string Descricao, decimal Valor, PagadorDespesa Pagador);

public record HistoricoResponse(DateTime Data, string Descricao, string? UsuarioNome);

public record ArquivoVeiculoResponse(
    Guid Id,
    TipoArquivoVeiculo Tipo,
    string? Descricao,
    string NomeOriginal,
    string TipoConteudo,
    long TamanhoBytes,
    DateTime EnviadoEm,
    string? EnviadoPorNome);

/// <summary>Veículo completo para a tela de edição: os campos do formulário + números calculados.</summary>
public class VeiculoDetalheResponse : VeiculoForm
{
    public Guid Id { get; set; }
    public StatusVeiculo Status { get; set; }
    public DateOnly? DataNegociacao { get; set; }
    public DateOnly? DataVenda { get; set; }
    public string AnoFormatado { get; set; } = "";
    /// <summary>False = custos, despesas e lucro vêm vazios (sem permissão "ver custo e lucro").</summary>
    public bool PodeVerCustos { get; set; }
    public decimal? TotalDespesasLoja { get; set; }
    public decimal? TotalDespesasProprietario { get; set; }
    public decimal? CustoTotal { get; set; }
    public decimal? LucroPrevisto { get; set; }
    public decimal? MargemPercentual { get; set; }
    public int DiasEmEstoque { get; set; }
    public List<DespesaResponse> Despesas { get; set; } = [];
    public List<HistoricoResponse> Historico { get; set; } = [];
    public List<ArquivoVeiculoResponse> Arquivos { get; set; } = [];
}
