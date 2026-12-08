using SystemOne.Domain.Usuarios;

namespace SystemOne.Tests;

public class PermissoesTests
{
    [Fact]
    public void Dono_pode_tudo_mesmo_sem_perfil()
    {
        var vinculo = new UsuarioLoja { Dono = true };
        Assert.Equal(Permissoes.Todas.Count, vinculo.PermissoesEfetivas().Count);
    }

    [Fact]
    public void Quem_nao_e_dono_tem_so_o_que_o_perfil_permite()
    {
        var perfil = new Perfil { Nome = "Vendas", Permissoes = [Permissoes.EstoqueVer, Permissoes.ClientesVer] };
        var vinculo = new UsuarioLoja { Perfil = perfil };

        Assert.Contains(Permissoes.EstoqueVer, vinculo.PermissoesEfetivas());
        Assert.DoesNotContain(Permissoes.EstoqueCustos, vinculo.PermissoesEfetivas());
    }

    [Fact]
    public void Sem_perfil_e_sem_ser_dono_nao_pode_nada()
    {
        Assert.Empty(new UsuarioLoja().PermissoesEfetivas());
    }

    [Fact]
    public void Perfil_ignora_permissoes_inventadas_e_repetidas()
    {
        var perfil = new Perfil
        {
            Nome = "  Financeiro ",
            Permissoes = [Permissoes.FinanceiroVer, "hacker.tudo", Permissoes.FinanceiroVer]
        };
        perfil.Normalizar();

        Assert.Equal("Financeiro", perfil.Nome);
        Assert.Equal([Permissoes.FinanceiroVer], perfil.Permissoes);
    }

    [Fact]
    public void Perfis_padrao_so_usam_permissoes_do_catalogo()
    {
        foreach (var (_, _, permissoes) in Permissoes.PerfisPadrao)
            Assert.All(permissoes, p => Assert.True(Permissoes.Existe(p), p));
    }

    [Fact]
    public void Codigos_do_catalogo_sao_unicos()
    {
        Assert.Equal(Permissoes.Catalogo.Count, Permissoes.Todas.Distinct().Count());
    }
}
