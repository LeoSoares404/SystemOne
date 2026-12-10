using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Lojas;

/// <summary>
/// Cria uma loja nova já pronta para uso: a loja, os perfis padrão e o login do dono.
/// Usado pelo administrador da plataforma e pelos dados de teste do desenvolvimento.
/// </summary>
public class CriacaoDeLoja(SystemOneDbContext db, IPasswordHasher<Usuario> hasher)
{
    public record DadosDono(string Nome, string Email, string Senha);

    public record Resultado(Loja? Loja, string? Erro);

    public async Task<Resultado> CriarAsync(Loja loja, DadosDono dono)
    {
        var email = dono.Email.Trim().ToLowerInvariant();

        if (await db.Usuarios.AnyAsync(u => u.Email == email))
            return new(null, "Já existe um login com este e-mail.");

        if (loja.Cnpj is not null && await db.Lojas.AnyAsync(l => l.Cnpj == loja.Cnpj))
            return new(null, "Já existe uma loja com este CNPJ.");

        var erroSenha = RegrasDeSenha.Validar(dono.Senha);
        if (erroSenha is not null) return new(null, erroSenha);

        db.Lojas.Add(loja);
        db.Empresas.Add(EmpresasDaLoja.PrincipalDe(loja));

        foreach (var (nome, descricao, permissoes) in Permissoes.PerfisPadrao)
            db.Perfis.Add(new Perfil { LojaId = loja.Id, Nome = nome, Descricao = descricao, Permissoes = [.. permissoes] });

        var usuario = new Usuario { Nome = dono.Nome.Trim(), Email = email };
        usuario.SenhaHash = hasher.HashPassword(usuario, dono.Senha);
        db.Usuarios.Add(usuario);

        db.UsuarioLojas.Add(new UsuarioLoja { LojaId = loja.Id, UsuarioId = usuario.Id, Dono = true });

        await db.SaveChangesAsync();
        return new(loja, null);
    }
}

public static class RegrasDeSenha
{
    /// <summary>Mínimo 8 caracteres, com letra e número. Null = senha ok.</summary>
    public static string? Validar(string? senha)
    {
        if (string.IsNullOrEmpty(senha) || senha.Length < 8)
            return "A senha precisa ter pelo menos 8 caracteres.";
        if (!senha.Any(char.IsLetter) || !senha.Any(char.IsDigit))
            return "A senha precisa ter letras e números.";
        return null;
    }
}
