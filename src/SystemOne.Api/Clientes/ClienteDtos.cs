using System.ComponentModel.DataAnnotations;
using SystemOne.Domain.Clientes;
using SystemOne.Domain.Comum;

namespace SystemOne.Api.Clientes;

public class ClienteForm
{
    public TipoPessoa TipoPessoa { get; set; } = TipoPessoa.Fisica;

    [Required(ErrorMessage = "Informe o nome.")]
    [MaxLength(150, ErrorMessage = "O nome pode ter no máximo 150 caracteres.")]
    public string Nome { get; set; } = "";

    [MaxLength(150)] public string? NomeFantasia { get; set; }
    [MaxLength(20)] public string? CpfCnpj { get; set; }

    [MaxLength(20)] public string? Rg { get; set; }
    [MaxLength(20)] public string? RgOrgaoEmissor { get; set; }
    public DateOnly? RgDataEmissao { get; set; }
    [MaxLength(20)] public string? CnhNumero { get; set; }
    [MaxLength(5)] public string? CnhCategoria { get; set; }
    [MaxLength(20)] public string? InscricaoEstadual { get; set; }

    public DateOnly? DataNascimento { get; set; }
    public Sexo? Sexo { get; set; }
    public EstadoCivil? EstadoCivil { get; set; }
    [MaxLength(80)] public string? Profissao { get; set; }
    [MaxLength(40)] public string? Nacionalidade { get; set; }
    [MaxLength(80)] public string? Naturalidade { get; set; }
    [MaxLength(150)] public string? NomeMae { get; set; }
    [MaxLength(150)] public string? NomePai { get; set; }

    [MaxLength(20)] public string? Celular { get; set; }
    [MaxLength(20)] public string? TelefoneFixo { get; set; }
    [MaxLength(20)] public string? TelefoneComercial { get; set; }

    [MaxLength(150)]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string? Email { get; set; }

    public Endereco Endereco { get; set; } = new();

    [MaxLength(100)] public string? ChavePix { get; set; }
    [MaxLength(4000)] public string? Observacoes { get; set; }

    public FichaFinanciamento Ficha { get; set; } = new();
}

public record ClienteListaItem(
    Guid Id,
    TipoPessoa TipoPessoa,
    string Nome,
    string? CpfCnpj,
    string? Celular,
    string? Cidade,
    string? Uf,
    DateTime CriadoEm);

public record ClienteListaResponse(List<ClienteListaItem> Itens, int Total, int Pagina, int TamanhoPagina);

public record DocumentoClienteResponse(
    Guid Id,
    TipoDocumentoCliente Tipo,
    string? Descricao,
    string NomeOriginal,
    string TipoConteudo,
    long TamanhoBytes,
    DateTime EnviadoEm,
    string? EnviadoPorNome);

public class ClienteDetalheResponse : ClienteForm
{
    public Guid Id { get; set; }
    public DateTime CriadoEm { get; set; }

    /// <summary>False = a ficha de financiamento vem vazia (sem permissão).</summary>
    public bool PodeVerFicha { get; set; }
    public List<DocumentoClienteResponse> Documentos { get; set; } = [];
}
