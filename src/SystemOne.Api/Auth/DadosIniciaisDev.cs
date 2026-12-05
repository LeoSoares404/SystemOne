using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Auth;

/// <summary>
/// SOMENTE EM DESENVOLVIMENTO: aplica as migrations e cria uma loja + usuário de teste
/// se o banco estiver vazio, pra você conseguir logar logo de cara.
/// </summary>
public static class DadosIniciaisDev
{
    public const string EmailDemo = "dono@castelo.dev";
    public const string SenhaDemo = "Castelo@123";

    public static async Task AplicarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SystemOneDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DadosIniciais");

        await db.Database.MigrateAsync();

        if (await db.Lojas.AnyAsync()) return;

        var loja = new Loja { NomeFantasia = "Castelo Automóveis (DEV)" };
        var dono = new Usuario
        {
            Nome = "Dono Castelo",
            Email = EmailDemo,
            Perfil = PerfilUsuario.Dono,
            LojaId = loja.Id
        };
        dono.SenhaHash = hasher.HashPassword(dono, SenhaDemo);

        db.Lojas.Add(loja);
        db.Usuarios.Add(dono);
        await db.SaveChangesAsync();

        logger.LogWarning("Loja de teste criada. Login: {Email} / Senha: {Senha}", EmailDemo, SenhaDemo);
    }
}
