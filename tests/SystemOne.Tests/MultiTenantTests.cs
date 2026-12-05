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

    private static (Loja castelo, Loja primo) CriarDuasLojasComUmUsuarioCada(string banco)
    {
        var castelo = new Loja { NomeFantasia = "Castelo Automóveis" };
        var primo = new Loja { NomeFantasia = "Loja do Primo" };

        using var ctx = CriarContexto(banco, lojaId: null);
        ctx.Lojas.AddRange(castelo, primo);
        ctx.Usuarios.Add(new Usuario { Nome = "Dono Castelo", Email = "dono@castelo.com", LojaId = castelo.Id, Perfil = PerfilUsuario.Dono });
        ctx.Usuarios.Add(new Usuario { Nome = "Dono Primo", Email = "dono@primo.com", LojaId = primo.Id, Perfil = PerfilUsuario.Dono });
        ctx.SaveChanges();

        return (castelo, primo);
    }

    [Fact]
    public void Loja_so_enxerga_os_proprios_usuarios()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmUsuarioCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        var usuarios = ctx.Usuarios.ToList();

        Assert.Single(usuarios);
        Assert.Equal("dono@castelo.com", usuarios[0].Email);
    }

    [Fact]
    public void Sem_loja_logada_nada_e_retornado()
    {
        var banco = Guid.NewGuid().ToString();
        CriarDuasLojasComUmUsuarioCada(banco);

        using var ctx = CriarContexto(banco, lojaId: null);

        Assert.Empty(ctx.Usuarios.ToList());
    }

    [Fact]
    public void LojaId_e_preenchido_automaticamente_com_a_loja_logada()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmUsuarioCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        var novo = new Usuario { Nome = "Administrativo", Email = "adm@castelo.com", Perfil = PerfilUsuario.Administrativo };
        ctx.Usuarios.Add(novo);
        ctx.SaveChanges();

        Assert.Equal(castelo.Id, novo.LojaId);
    }

    [Fact]
    public void Nao_e_possivel_gravar_na_loja_de_outro()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, primo) = CriarDuasLojasComUmUsuarioCada(banco);

        using var ctx = CriarContexto(banco, castelo.Id);
        ctx.Usuarios.Add(new Usuario { Nome = "Intruso", Email = "x@x.com", LojaId = primo.Id, Perfil = PerfilUsuario.Dono });

        Assert.Throws<InvalidOperationException>(() => ctx.SaveChanges());
    }

    [Fact]
    public void Excluir_faz_soft_delete()
    {
        var banco = Guid.NewGuid().ToString();
        var (castelo, _) = CriarDuasLojasComUmUsuarioCada(banco);

        using (var ctx = CriarContexto(banco, castelo.Id))
        {
            var usuario = ctx.Usuarios.Single();
            ctx.Usuarios.Remove(usuario);
            ctx.SaveChanges();
        }

        using (var ctx = CriarContexto(banco, castelo.Id))
        {
            Assert.Empty(ctx.Usuarios.ToList());                     // some das telas...
            var noBanco = ctx.Usuarios.IgnoreQueryFilters()
                .Single(u => u.Email == "dono@castelo.com");         // ...mas continua no banco
            Assert.True(noBanco.Excluido);
            Assert.NotNull(noBanco.ExcluidoEm);
        }
    }
}
