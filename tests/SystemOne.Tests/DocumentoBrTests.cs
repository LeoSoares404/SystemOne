using SystemOne.Domain.Clientes;
using SystemOne.Domain.Comum;

namespace SystemOne.Tests;

public class DocumentoBrTests
{
    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-24", false)] // dígito errado
    [InlineData("111.111.111-11", false)] // todos iguais
    [InlineData("1234567890", false)]     // curto
    [InlineData(null, false)]
    public void Valida_cpf(string? cpf, bool esperado) => Assert.Equal(esperado, DocumentoBr.CpfValido(cpf));

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000181", true)]
    [InlineData("11.222.333/0001-80", false)]
    [InlineData("00.000.000/0000-00", false)]
    public void Valida_cnpj(string cnpj, bool esperado) => Assert.Equal(esperado, DocumentoBr.CnpjValido(cnpj));

    [Fact]
    public void Formata_cpf_e_cnpj()
    {
        Assert.Equal("529.982.247-25", DocumentoBr.Formatar("52998224725"));
        Assert.Equal("11.222.333/0001-81", DocumentoBr.Formatar("11222333000181"));
    }

    [Fact]
    public void Cliente_normaliza_dados()
    {
        var c = new Cliente
        {
            Nome = "  Maria   da  Silva ",
            CpfCnpj = "529.982.247-25",
            Email = " Maria@Email.COM ",
            CnhCategoria = "ab",
            NomeFantasia = "não deveria ficar",
        };
        c.Endereco.Cep = "79.800-000";
        c.Endereco.Uf = "ms";
        c.Ficha.Referencias = [new() { Nome = "  João " }, new() { Nome = "  " }];

        c.Normalizar();

        Assert.Equal("Maria da Silva", c.Nome);
        Assert.Equal("52998224725", c.CpfCnpj);
        Assert.Equal("maria@email.com", c.Email);
        Assert.Equal("AB", c.CnhCategoria);
        Assert.Equal("79800000", c.Endereco.Cep);
        Assert.Equal("MS", c.Endereco.Uf);
        Assert.Null(c.NomeFantasia);
        Assert.Single(c.Ficha.Referencias);
        Assert.Equal("João", c.Ficha.Referencias[0].Nome);
    }

    [Fact]
    public void Pessoa_juridica_perde_campos_de_pessoa_fisica()
    {
        var c = new Cliente { Nome = "Auto Peças Ltda", TipoPessoa = TipoPessoa.Juridica, Rg = "123", DataNascimento = new DateOnly(1990, 1, 1) };
        c.Normalizar();
        Assert.Null(c.Rg);
        Assert.Null(c.DataNascimento);
    }
}
