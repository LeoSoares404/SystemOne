using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Clientes;

/// <summary>
/// Cliente da loja (quem compra, vende ou consigna um carro).
/// Dividido em duas partes:
/// - Cadastro básico: o necessário para o contrato (rápido de preencher).
/// - Ficha de financiamento: só quando o cliente vai financiar (renda, cônjuge, referências).
/// </summary>
public class Cliente : EntidadeDaLoja
{
    public TipoPessoa TipoPessoa { get; set; } = TipoPessoa.Fisica;

    /// <summary>Nome completo (PF) ou razão social (PJ).</summary>
    public required string Nome { get; set; }

    /// <summary>Só PJ.</summary>
    public string? NomeFantasia { get; set; }

    /// <summary>CPF ou CNPJ, só dígitos.</summary>
    public string? CpfCnpj { get; set; }

    // ===== Documentos (PF) =====
    public string? Rg { get; set; }
    public string? RgOrgaoEmissor { get; set; }
    public DateOnly? RgDataEmissao { get; set; }
    public string? CnhNumero { get; set; }
    public string? CnhCategoria { get; set; }

    /// <summary>Só PJ.</summary>
    public string? InscricaoEstadual { get; set; }

    // ===== Dados pessoais (PF) =====
    public DateOnly? DataNascimento { get; set; }
    public Sexo? Sexo { get; set; }
    public EstadoCivil? EstadoCivil { get; set; }
    public string? Profissao { get; set; }
    public string? Nacionalidade { get; set; }
    public string? Naturalidade { get; set; }
    public string? NomeMae { get; set; }
    public string? NomePai { get; set; }

    // ===== Contato =====
    public string? Celular { get; set; }
    public string? TelefoneFixo { get; set; }
    public string? TelefoneComercial { get; set; }
    public string? Email { get; set; }
    public Endereco Endereco { get; set; } = new();

    public string? ChavePix { get; set; }
    public string? Observacoes { get; set; }

    // ===== Ficha de financiamento (opcional) =====
    public FichaFinanciamento Ficha { get; set; } = new();

    public List<ClienteDocumento> Documentos { get; set; } = [];

    /// <summary>Padroniza antes de salvar.</summary>
    public void Normalizar()
    {
        Nome = string.Join(' ', Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        CpfCnpj = DocumentoBr.SoDigitos(CpfCnpj);
        Endereco.Cep = DocumentoBr.SoDigitos(Endereco.Cep);
        Endereco.Uf = Endereco.Uf?.Trim().ToUpperInvariant();
        Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim().ToLowerInvariant();
        // Telefones guardados só com dígitos: a busca e o WhatsApp ficam mais fáceis.
        Celular = DocumentoBr.SoDigitos(Celular);
        TelefoneFixo = DocumentoBr.SoDigitos(TelefoneFixo);
        TelefoneComercial = DocumentoBr.SoDigitos(TelefoneComercial);
        Ficha.Conjuge.Celular = DocumentoBr.SoDigitos(Ficha.Conjuge.Celular);
        Ficha.EmpresaCnpj = DocumentoBr.SoDigitos(Ficha.EmpresaCnpj);
        CnhCategoria = CnhCategoria?.Trim().ToUpperInvariant();
        Rg = Rg?.Trim().ToUpperInvariant();
        RgOrgaoEmissor = RgOrgaoEmissor?.Trim().ToUpperInvariant();
        CnhNumero = DocumentoBr.SoDigitos(CnhNumero);
        Ficha.Conjuge.Cpf = DocumentoBr.SoDigitos(Ficha.Conjuge.Cpf);
        Ficha.Referencias = Ficha.Referencias
            .Where(r => !string.IsNullOrWhiteSpace(r.Nome))
            .Select(r => { r.Nome = r.Nome.Trim(); return r; })
            .ToList();

        if (TipoPessoa == TipoPessoa.Juridica)
        {
            // Campos de pessoa física não fazem sentido para empresa.
            Rg = RgOrgaoEmissor = CnhNumero = CnhCategoria = null;
            RgDataEmissao = DataNascimento = null;
            Sexo = null;
            EstadoCivil = null;
        }
        else
        {
            NomeFantasia = InscricaoEstadual = null;
        }
    }
}

/// <summary>Dados que a financeira pede na proposta de financiamento.</summary>
public class FichaFinanciamento
{
    public string? EmpresaTrabalho { get; set; }
    public string? EmpresaCnpj { get; set; }
    public string? EmpresaTelefone { get; set; }
    public string? Cargo { get; set; }
    public DateOnly? DataAdmissao { get; set; }
    public decimal? RendaMensal { get; set; }
    public decimal? OutrasRendas { get; set; }
    public string? OutrasRendasOrigem { get; set; }

    public TipoResidencia? TipoResidencia { get; set; }

    /// <summary>Texto livre, ex.: "5 anos".</summary>
    public string? TempoResidencia { get; set; }

    public Conjuge Conjuge { get; set; } = new();
    public List<Referencia> Referencias { get; set; } = [];
}

public class Conjuge
{
    public string? Nome { get; set; }
    public string? Cpf { get; set; }
    public DateOnly? DataNascimento { get; set; }
    public string? Celular { get; set; }
    public string? EmpresaTrabalho { get; set; }
    public decimal? Renda { get; set; }
}

public class Referencia
{
    public TipoReferencia Tipo { get; set; } = TipoReferencia.Pessoal;
    public string Nome { get; set; } = "";
    public string? Telefone { get; set; }
}
