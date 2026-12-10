using Microsoft.EntityFrameworkCore;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;
using SystemOne.Infrastructure.Tenancy;

namespace SystemOne.Tests;

/// <summary>
/// Testes mais importantes do sistema: garantem que uma loja NUNCA enxerga dado de outra.
/// </summary>
public class MultiTenantTests
{
    private sealed class LojaFixa(Guid? lojaId) : ILojaAtual
    {
        public Guid? LojaId { get; } = lojaId;
    }

    private static SystemOneDbContext CriarContexto(string banco, Guid? lojaId) =>
        new(new DbContextOptionsBuilder<SystemOneDbContext>().UseInMemoryDatabase(banco).Options,
            new LojaFixa(lojaId));

    private static (Loja castelo, Loja primo) CriarDuasLojasComUmPerfilCada(string banco)
    {
        var castelo = new Loja { NomeFantasia = "Castelo Automóveis" };
        var primo = new Loja { NomeFantasia = "Loja do Primo" };

        using var ctx = CriarContexto(banco, lojaId: null);
        ctx.Lojas.AddRange(castelo, primo);
        ctx.Perfis.Add(new Perfil { Nome = "Financeiro Castelo", LojaId = castelo.Id });
        ctx.Perfis.Add(new Perfil { Nome = "Financeiro Primo", LojaId = primo.Id });
        ctx.SaveChanges();

        return (castelo, primo);
    }

    [Fact]
    public void Loja_so_enxerga_os_proprios_registros()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmPerfilCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        var perfis = ctx.Perfis.ToList();

        Assert.Single(perfis);
        Assert.Equal("Financeiro Castelo", perfis[0].Nome);
    }

    [Fact]
    public void Sem_loja_logada_nada_e_retornado()
    {
        var banco = Guid.NewGuid().ToString();
        CriarDuasLojasComUmPerfilCada(banco);

        using var ctx = CriarContexto(banco, lojaId: null);

        Assert.Empty(ctx.Perfis.ToList());
    }

    [Fact]
    public void LojaId_e_preenchido_automaticamente_com_a_loja_logada()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmPerfilCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        var novo = new Perfil { Nome = "Vendas" };
        ctx.Perfis.Add(novo);
        ctx.SaveChanges();

        Assert.Equal(castelo.Id, novo.LojaId);
    }

    [Fact]
    public void Nao_e_possivel_gravar_na_loja_de_outro()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, primo) = CriarDuasLojasComUmPerfilCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        ctx.Perfis.Add(new Perfil { Nome = "Intruso", LojaId = primo.Id });

        Assert.Throws<InvalidOperationException>(() => ctx.SaveChanges());
    }

    [Fact]
    public void Excluir_faz_soft_delete()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmPerfilCada(banco);

        using (var ctx = CriarContexto(banco, castelo.Id))
        {
            var perfil = ctx.Perfis.Single();
            ctx.Perfis.Remove(perfil);
            ctx.SaveChanges();
        }

        using (var ctx = CriarContexto(banco, castelo.Id))
        {
            Assert.Empty(ctx.Perfis.ToList());                       // some das telas...
            var noBanco = ctx.Perfis.IgnoreQueryFilters()
                .Single(p => p.Nome == "Financeiro Castelo");        // ...mas continua no banco
            Assert.True(noBanco.Excluido);
            Assert.NotNull(noBanco.ExcluidoEm);
        }
    }

    [Fact]
    public void Empresas_CNPJ_de_uma_loja_nao_aparecem_na_outra()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, primo) = CriarDuasLojasComUmPerfilCada(banco);
        using (var ctx = CriarContexto(banco, lojaId: null))
        {
            ctx.Empresas.Add(new Empresa { LojaId = castelo.Id, Nome = "Castelo 1", Principal = true });
            ctx.Empresas.Add(new Empresa { LojaId = castelo.Id, Nome = "Castelo 2" });
            ctx.Empresas.Add(new Empresa { LojaId = primo.Id, Nome = "Primo", Principal = true });
            ctx.SaveChanges();
        }

        using var daCastelo = CriarContexto(banco, castelo.Id);
        Assert.Equal(new[] { "Castelo 1", "Castelo 2" }, daCastelo.Empresas.OrderBy(e => e.Nome).Select(e => e.Nome).ToArray());
    }
}
