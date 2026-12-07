namespace SystemOne.Domain.Clientes;

public enum TipoPessoa
{
    Fisica = 1,
    Juridica = 2
}

public enum EstadoCivil
{
    Solteiro = 1,
    Casado = 2,
    UniaoEstavel = 3,
    Divorciado = 4,
    Viuvo = 5,
    Separado = 6
}

public enum Sexo
{
    Masculino = 1,
    Feminino = 2,
    NaoInformado = 9
}

public enum TipoResidencia
{
    Propria = 1,
    Alugada = 2,
    Financiada = 3,
    Familiar = 4,
    Funcional = 5,
    Outra = 9
}

public enum TipoReferencia
{
    Pessoal = 1,
    Comercial = 2
}

public enum TipoDocumentoCliente
{
    Rg = 1,
    Cnh = 2,
    ComprovanteResidencia = 3,
    ComprovanteRenda = 4,
    ContratoSocial = 5,
    Outro = 99
}
