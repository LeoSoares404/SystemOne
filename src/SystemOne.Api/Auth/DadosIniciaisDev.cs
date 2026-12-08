using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Lojas;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Auth;

/// <summary>
/// SOMENTE EM DESENVOLVIMENTO: aplica as migrations e, com o banco vazio, cria:
/// - o administrador da plataforma (você);
/// - uma loja de teste com o dono.
/// </summary>
public static class DadosIniciaisDev
{
    public const string EmailAdmin = "admin@systemone.dev";
    public const string SenhaAdmin = "Admin@123";
    public const string EmailDemo = "dono@castelo.dev";
    public const string SenhaDemo = "Castelo@123";

    public static async Task AplicarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SystemOneDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DadosIniciais");

        await db.Database.MigrateAsync();

        if (!await db.Usuarios.AnyAsync(u => u.AdministradorPlataforma))
        {
            var admin = new Usuario { Nome = "Administrador SystemOne", Email = EmailAdmin, AdministradorPlataforma = true };
            admin.SenhaHash = hasher.HashPassword(admin, SenhaAdmin);
            db.Usuarios.Add(admin);
            await db.SaveChangesAsync();
            logger.LogWarning("Administrador da plataforma criado. Login: {Email} / Senha: {Senha}", EmailAdmin, SenhaAdmin);
        }

        if (await db.Lojas.AnyAsync()) return;

        var criacao = scope.ServiceProvider.GetRequiredService<CriacaoDeLoja>();
        var resultado = await criacao.CriarAsync(
            new Loja { NomeFantasia = "Castelo Automóveis (DEV)" },
            new CriacaoDeLoja.DadosDono("Dono Castelo", EmailDemo, SenhaDemo));

        if (resultado.Erro is null)
            logger.LogWarning("Loja de teste criada. Login: {Email} / Senha: {Senha}", EmailDemo, SenhaDemo);
        else
            logger.LogError("Não foi possível criar a loja de teste: {Erro}", resultado.Erro);
    }
}
