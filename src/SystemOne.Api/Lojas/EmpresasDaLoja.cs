using Microsoft.EntityFrameworkCore;
using SystemOne.Domain.Lojas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Lojas;

/// <summary>
/// Garante que toda loja tenha a empresa principal e que nada fique sem empresa.
/// Roda ao subir a API (em qualquer ambiente). Se não houver nada a ajustar, não faz nada.
/// - Loja sem empresa: cria a principal com os dados da loja (nome, CNPJ, endereço...).
/// - Veículo, venda, conta, caixa e consulta de placa sem empresa: vão para a principal.
/// </summary>
public static class EmpresasDaLoja
{
    public static Empresa PrincipalDe(Loja loja) => new()
    {
        LojaId = loja.Id,
        Nome = loja.NomeFantasia,
        RazaoSocial = loja.RazaoSocial,
        Cnpj = loja.Cnpj,
        InscricaoEstadual = loja.InscricaoEstadual,
        Telefone = loja.Telefone,
        Email = loja.Email,
        Endereco = new Domain.Comum.Endereco
        {
            Cep = loja.Endereco.Cep, Logradouro = loja.Endereco.Logradouro, Numero = loja.Endereco.Numero,
            Complemento = loja.Endereco.Complemento, Bairro = loja.Endereco.Bairro,
            Cidade = loja.Endereco.Cidade, Uf = loja.Endereco.Uf
        },
        Principal = true
    };

    public static async Task AjustarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SystemOneDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Empresas");

        var lojas = await db.Lojas.ToListAsync();
        var comEmpresa = await db.Empresas.IgnoreQueryFilters().Where(e => !e.Excluido)
            .Select(e => e.LojaId).Distinct().ToListAsync();

        foreach (var loja in lojas.Where(l => !comEmpresa.Contains(l.Id)))
        {
            db.Empresas.Add(PrincipalDe(loja));
            logger.LogInformation("Empresa principal criada para a loja {Loja}.", loja.NomeFantasia);
        }
        await db.SaveChangesAsync();

        var principais = await db.Empresas.IgnoreQueryFilters()
            .Where(e => !e.Excluido && e.Principal)
            .Select(e => new { e.LojaId, e.Id }).ToListAsync();

        // Poucos registros e só na primeira vez: faz na memória (simples e sem SQL especial)
        var n = 0;
        foreach (var p in principais)
        {
            var veiculos = await db.Veiculos.IgnoreQueryFilters().Where(v => v.LojaId == p.LojaId).ToListAsync();
            foreach (var v in veiculos.Where(v => v.EmpresaId == null)) { v.EmpresaId = p.Id; n++; }
            var empresaDoCarro = veiculos.ToDictionary(v => v.Id, v => v.EmpresaId);

            foreach (var v in await db.Vendas.IgnoreQueryFilters().Where(v => v.LojaId == p.LojaId && v.EmpresaId == null).ToListAsync())
            { v.EmpresaId = empresaDoCarro.GetValueOrDefault(v.VeiculoId) ?? p.Id; n++; }

            foreach (var l in await db.Lancamentos.IgnoreQueryFilters().Where(l => l.LojaId == p.LojaId && l.EmpresaId == null).ToListAsync())
            { l.EmpresaId = (l.VeiculoId is { } vid ? empresaDoCarro.GetValueOrDefault(vid) : null) ?? p.Id; n++; }

            foreach (var c in await db.ContasFinanceiras.IgnoreQueryFilters().Where(c => c.LojaId == p.LojaId && c.EmpresaId == null).ToListAsync())
            { c.EmpresaId = p.Id; n++; }

            // Consultas de placa antigas: cobradas na principal
            foreach (var c in await db.ConsultasPlaca.IgnoreQueryFilters().Where(c => c.LojaId == p.LojaId && c.EmpresaId == null).ToListAsync())
            { c.EmpresaId = p.Id; n++; }
        }
        if (n > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("{Quantidade} registros ligados à empresa principal da loja.", n);
        }
    }
}
