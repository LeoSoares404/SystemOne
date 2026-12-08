using SystemOne.Domain.Arquivos;
using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Funcionarios;

public enum TipoComissao
{
    /// <summary>Não ganha comissão (lavador, financeiro...). Não aparece como vendedor na negociação.</summary>
    Nenhuma = 0,

    /// <summary>Valor fixo por carro vendido. Vem sugerido na negociação.</summary>
    ValorFixo = 1,

    /// <summary>Percentual sobre o valor da venda (ex.: 5% na loja do primo). Vem sugerido na negociação.</summary>
    Percentual = 2,

    /// <summary>Ganha comissão, mas o valor é combinado em cada venda (como na Castelo).</summary>
    InformarNaVenda = 3
}

public enum TipoDocumentoFuncionario
{
    Rg = 1,
    Cnh = 2,
    Ctps = 3,
    ComprovanteResidencia = 4,
    Contrato = 5,
    Atestado = 6,
    Outro = 99
}

/// <summary>
/// Pessoa que trabalha na loja. É cadastro de RH: pode não ter login no sistema
/// (vendedor normalmente não tem). Se tiver, o vínculo do usuário aponta para cá.
/// </summary>
public class Funcionario : EntidadeDaLoja
{
    // ===== Dados pessoais =====
    public required string Nome { get; set; }
    public string? Cpf { get; set; }
    public string? Rg { get; set; }
    public string? RgOrgaoEmissor { get; set; }
    public DateOnly? DataNascimento { get; set; }

    // ===== Contato =====
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public Endereco Endereco { get; set; } = new();

    // ===== Trabalho =====
    public string? Cargo { get; set; }
    public DateOnly? DataAdmissao { get; set; }

    /// <summary>Preenchida = desligado. Some das listas de vendedores, mas o histórico fica.</summary>
    public DateOnly? DataDesligamento { get; set; }

    public string? Pis { get; set; }
    public string? CtpsNumero { get; set; }
    public string? CtpsSerie { get; set; }

    // ===== Remuneração (protegido pela permissão "ver salário e comissão") =====
    public decimal? SalarioFixo { get; set; }
    public TipoComissao TipoComissao { get; set; } = TipoComissao.Nenhuma;

    /// <summary>R$ por carro (ValorFixo) ou % da venda (Percentual).</summary>
    public decimal? ValorComissao { get; set; }

    public string? ChavePix { get; set; }
    public string? Banco { get; set; }
    public string? Agencia { get; set; }
    public string? Conta { get; set; }

    public string? Observacoes { get; set; }

    public List<FeriasFuncionario> Ferias { get; set; } = [];
    public List<FuncionarioDocumento> Documentos { get; set; } = [];

    public bool Ativo => DataDesligamento is null;

    /// <summary>Pode ser escolhido como vendedor na negociação.</summary>
    public bool RecebeComissao => TipoComissao != TipoComissao.Nenhuma;

    /// <summary>A comissão já tem uma regra (R$ ou %) que pode ser sugerida na negociação.</summary>
    public bool TemComissaoPadrao => TipoComissao is TipoComissao.ValorFixo or TipoComissao.Percentual;

    /// <summary>
    /// Comissão SUGERIDA para uma venda, pela regra atual do funcionário
    /// (zero quando não tem comissão ou quando ela é combinada na hora).
    /// A venda guarda o valor confirmado (snapshot): se a regra mudar depois,
    /// as vendas antigas não mudam.
    /// </summary>
    public decimal CalcularComissao(decimal valorVenda) => TipoComissao switch
    {
        TipoComissao.ValorFixo => Math.Round(ValorComissao ?? 0, 2),
        TipoComissao.Percentual => Math.Round(valorVenda * (ValorComissao ?? 0) / 100m, 2),
        _ => 0
    };

    public void Normalizar()
    {
        Nome = string.Join(' ', Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Cpf = DocumentoBr.SoDigitos(Cpf);
        Celular = DocumentoBr.SoDigitos(Celular);
        Pis = DocumentoBr.SoDigitos(Pis);
        Rg = Rg?.Trim().ToUpperInvariant();
        RgOrgaoEmissor = RgOrgaoEmissor?.Trim().ToUpperInvariant();
        Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim().ToLowerInvariant();
        Endereco.Cep = DocumentoBr.SoDigitos(Endereco.Cep);
        Endereco.Uf = Endereco.Uf?.Trim().ToUpperInvariant();

        if (!TemComissaoPadrao) ValorComissao = null;
    }
}

public class FeriasFuncionario : EntidadeDaLoja
{
    public Guid FuncionarioId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    public string? Observacao { get; set; }

    /// <summary>Dias corridos, contando o primeiro e o último.</summary>
    public int Dias => Fim.DayNumber - Inicio.DayNumber + 1;
}

public class FuncionarioDocumento : EntidadeDaLoja
{
    public Guid FuncionarioId { get; set; }
    public Guid ArquivoId { get; set; }
    public Arquivo Arquivo { get; set; } = null!;
    public TipoDocumentoFuncionario Tipo { get; set; } = TipoDocumentoFuncionario.Outro;
    public string? Descricao { get; set; }
}
