using System.ComponentModel.DataAnnotations;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Funcionarios;

namespace SystemOne.Api.Funcionarios;

public class FuncionarioForm
{
    [Required(ErrorMessage = "Informe o nome.")]
    [MaxLength(150, ErrorMessage = "O nome pode ter no máximo 150 caracteres.")]
    public string Nome { get; set; } = "";

    [MaxLength(14)] public string? Cpf { get; set; }
    [MaxLength(20)] public string? Rg { get; set; }
    [MaxLength(20)] public string? RgOrgaoEmissor { get; set; }
    public DateOnly? DataNascimento { get; set; }

    [MaxLength(20)] public string? Celular { get; set; }
    [MaxLength(150)][EmailAddress(ErrorMessage = "E-mail inválido.")] public string? Email { get; set; }
    public Endereco Endereco { get; set; } = new();

    [MaxLength(60)] public string? Cargo { get; set; }
    public DateOnly? DataAdmissao { get; set; }
    public DateOnly? DataDesligamento { get; set; }
    [MaxLength(14)] public string? Pis { get; set; }
    [MaxLength(20)] public string? CtpsNumero { get; set; }
    [MaxLength(10)] public string? CtpsSerie { get; set; }

    // ===== Remuneração (só com a permissão "ver salário e comissão") =====
    [Range(0, 9_999_999, ErrorMessage = "Salário inválido.")] public decimal? SalarioFixo { get; set; }
    public TipoComissao TipoComissao { get; set; } = TipoComissao.Nenhuma;
    [Range(0, 9_999_999, ErrorMessage = "Valor da comissão inválido.")] public decimal? ValorComissao { get; set; }
    [MaxLength(100)] public string? ChavePix { get; set; }
    [MaxLength(60)] public string? Banco { get; set; }
    [MaxLength(10)] public string? Agencia { get; set; }
    [MaxLength(20)] public string? Conta { get; set; }

    [MaxLength(4000)] public string? Observacoes { get; set; }
}

public class FeriasForm
{
    [Required(ErrorMessage = "Informe o início das férias.")] public DateOnly? Inicio { get; set; }
    [Required(ErrorMessage = "Informe o fim das férias.")] public DateOnly? Fim { get; set; }
    [MaxLength(200)] public string? Observacao { get; set; }
}

public record FuncionarioListaItem(
    Guid Id,
    string Nome,
    string? Cargo,
    string? Celular,
    DateOnly? DataAdmissao,
    bool Ativo,
    TipoComissao? TipoComissao,   // null = sem permissão de ver remuneração
    decimal? ValorComissao);

public record FuncionarioListaResponse(List<FuncionarioListaItem> Itens, int Total, int Ativos);

public record FeriasResponse(Guid Id, DateOnly Inicio, DateOnly Fim, int Dias, string? Observacao);

public record DocumentoFuncionarioResponse(
    Guid Id, TipoDocumentoFuncionario Tipo, string? Descricao, string NomeOriginal, string TipoConteudo,
    long TamanhoBytes, DateTime EnviadoEm, string? EnviadoPorNome);

public class FuncionarioDetalheResponse : FuncionarioForm
{
    public Guid Id { get; set; }
    public DateTime CriadoEm { get; set; }
    public bool Ativo { get; set; }

    /// <summary>False = salário, comissão, dados bancários e férias vêm vazios.</summary>
    public bool PodeVerRemuneracao { get; set; }

    public List<FeriasResponse> Ferias { get; set; } = [];
    public List<DocumentoFuncionarioResponse> Documentos { get; set; } = [];
}
