using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Placas;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Consulta de placa no cadastro do veículo. Cada consulta custa (mesmo sem achar o carro),
/// então: só roda quando a pessoa clica, a mesma placa é reaproveitada por 30 dias e tudo fica registrado.
/// </summary>
[ApiController]
[Route("api/placas")]
[Permissao(Permissoes.EstoqueEditar)]
public class PlacasController(SystemOneDbContext db, AcessoAtual acesso, ServicoConsultaPlaca servico) : ControllerBase
{
    /// <param name="EmpresaId">Empresa que paga a consulta (no cadastro do carro: a dona dele). Vazio: a escolhida no topo.</param>
    public record ConsultaForm(string? Placa, Guid? EmpresaId = null);

    public record RestricoesPlaca(bool? AlienacaoFiduciaria, bool? Administrativa, bool? Judicial);
    public record VersaoFipePlaca(string? Codigo, string? Versao, decimal? Valor, string? Combustivel);
    public record FipePlaca(string? Codigo, decimal? Valor, List<VersaoFipePlaca> Versoes);

    /// <summary>Dados do veículo no formato do SystemOne (já mapeados para os campos do cadastro).</summary>
    public record DadosPlaca(
        string Marca, string Modelo, string? Versao, int? AnoFabricacao, int? AnoModelo, string? Cor,
        Combustivel? Combustivel, string? CombustivelOriginal, TipoVeiculo? Tipo, string? Cidade, string? Uf,
        bool? RouboFurto, RestricoesPlaca? Restricoes, FipePlaca? Fipe);

    public record ResultadoConsulta(
        string Placa, bool Encontrado, bool Reaproveitada, DateTime ConsultadaEm, string? ConsultadaPor,
        decimal? Preco, bool Gratis, DadosPlaca? Dados, bool ChaveDeTeste);

    private static readonly JsonSerializerOptions JsonDados = new(JsonSerializerDefaults.Web);

    /// <summary>Diz para a tela se o botão "Consultar placa" deve aparecer.</summary>
    [HttpGet("status")]
    public object Status() => new { disponivel = servico.Configurado, chaveDeTeste = servico.ChaveDeTeste };

    [HttpPost("consulta")]
    public async Task<ActionResult<ResultadoConsulta>> Consultar(ConsultaForm form, CancellationToken ct)
    {
        var placa = ConsultaPlaca.NormalizarPlaca(form.Placa);
        if (!ConsultaPlaca.PlacaValida(placa))
            return BadRequest(new { mensagem = "Placa inválida. Use o formato ABC1234 ou ABC1D23." });

        var acessoAtual = (await acesso.ObterAsync())!;
        var lojaId = acessoAtual.LojaId!.Value;
        var agora = DateTime.UtcNow;

        // Já consultada (e encontrada) por esta loja nos últimos 30 dias: reaproveita, sem custo
        var anterior = await db.ConsultasPlaca.AsNoTracking()
            .Where(c => c.Placa == placa && c.Encontrado && c.ConsultadaEm >= agora.AddDays(-ConsultaPlaca.DiasReaproveitamento))
            .OrderByDescending(c => c.ConsultadaEm).FirstOrDefaultAsync(ct);
        if (anterior?.Dados is not null)
            return new ResultadoConsulta(placa, true, true, anterior.ConsultadaEm, anterior.UsuarioNome, null, true,
                JsonSerializer.Deserialize<DadosPlaca>(anterior.Dados, JsonDados), servico.ChaveDeTeste);

        var r = await servico.ConsultarAsync(placa, lojaId, Relogio.Hoje(), ct);
        if (r.Consulta is null)
            return StatusCode((int)r.Status is >= 400 and < 500 ? StatusCodes.Status400BadRequest : StatusCodes.Status503ServiceUnavailable,
                new { mensagem = r.Erro });

        var c = r.Consulta;
        var encontrado = c.Result == "found" && c.Vehicle is not null;
        var dados = encontrado ? Mapear(c.Vehicle!) : null;

        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId);
        // A consulta entra na fatura desta empresa (CNPJ)
        var empresaId = form.EmpresaId is { } pedida && await db.Empresas.AnyAsync(e => e.Id == pedida, ct)
            ? pedida
            : acessoAtual.EmpresaParaLancar;
        var registro = new ConsultaPlaca
        {
            EmpresaId = empresaId,
            Placa = placa,
            ConsultadaEm = agora,
            UsuarioId = usuarioId == Guid.Empty ? null : usuarioId,
            UsuarioNome = User.FindFirst(ClaimTypes.Name)?.Value ?? User.FindFirst(JwtRegisteredClaimNames.Name)?.Value,
            Encontrado = encontrado,
            Gratis = c.Free == true,
            Preco = c.Free == true ? null : c.Price?.Amount,
            IdFornecedor = c.Id,
            Dados = dados is null ? null : JsonSerializer.Serialize(dados, JsonDados)
        };
        db.ConsultasPlaca.Add(registro);
        await db.SaveChangesAsync(ct);

        return new ResultadoConsulta(placa, encontrado, false, agora, registro.UsuarioNome, registro.Preco, registro.Gratis,
            dados, servico.ChaveDeTeste);
    }

    /// <summary>Histórico de consultas da loja (para conferir o que foi gasto).</summary>
    [HttpGet("consultas")]
    public async Task<object> Historico(int dias = 30)
    {
        dias = Math.Clamp(dias, 1, 366);
        var desde = DateTime.UtcNow.AddDays(-dias);
        var lista = await db.ConsultasPlaca.AsNoTracking()
            .Where(c => c.ConsultadaEm >= desde).OrderByDescending(c => c.ConsultadaEm).Take(500)
            .Select(c => new { c.Placa, c.ConsultadaEm, c.UsuarioNome, c.Encontrado, c.Preco, c.Gratis })
            .ToListAsync();
        return new { itens = lista, quantidade = lista.Count, total = lista.Sum(c => c.Preco ?? 0) };
    }

    // ===================== CONVERSÃO =====================

    private static DadosPlaca Mapear(ServicoConsultaPlaca.Veiculo v)
    {
        var marca = (v.Brand ?? "").Trim().ToUpperInvariant();
        var modelo = !string.IsNullOrWhiteSpace(v.Version) ? v.Version!.Trim() : (v.Model ?? "").Trim();
        return new DadosPlaca(
            marca, modelo, v.Version?.Trim(), v.ManufactureYear, v.ModelYear, Capitalizar(v.Color),
            MapearCombustivel(v.Fuel), v.Fuel, MapearTipo(v.Type), Capitalizar(v.City), v.State?.Trim().ToUpperInvariant(),
            v.Theft,
            // null = a base não informou (não é "sem restrição")
            v.Restrictions is null ? null : new RestricoesPlaca(v.Restrictions.Lien, v.Restrictions.Administrative, v.Restrictions.Judicial),
            v.Fipe is null ? null : new FipePlaca(v.Fipe.Code, v.Fipe.Amount,
                (v.Fipe.Versions ?? []).Select(x => new VersaoFipePlaca(x.Code, x.Version, x.Amount, x.Fuel)).ToList()));
    }

    private static string? Capitalizar(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Trim().ToLowerInvariant();
        return string.Join(' ', t.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p is "de" or "do" or "da" or "dos" or "das" or "e" ? p : char.ToUpperInvariant(p[0]) + p[1..]));
    }

    private static Combustivel? MapearCombustivel(string? f)
    {
        var x = (f ?? "").ToUpperInvariant();
        if (x.Length == 0) return null;
        if (x.Contains("ELETRIC") || x.Contains("ELÉTRIC")) return x.Contains("GASOLINA") || x.Contains("HIBRID") ? Combustivel.Hibrido : Combustivel.Eletrico;
        if (x.Contains("HIBRID") || x.Contains("HÍBRID")) return Combustivel.Hibrido;
        if (x.Contains("FLEX") || (x.Contains("ALCOOL") || x.Contains("ÁLCOOL") || x.Contains("ETANOL")) && x.Contains("GASOLINA")) return Combustivel.Flex;
        if (x.Contains("DIESEL")) return Combustivel.Diesel;
        if (x.Contains("GNV") || x.Contains("GAS NATURAL")) return Combustivel.Gnv;
        if (x.Contains("ALCOOL") || x.Contains("ÁLCOOL") || x.Contains("ETANOL")) return Combustivel.Etanol;
        if (x.Contains("GASOLINA")) return Combustivel.Gasolina;
        return null;
    }

    private static TipoVeiculo? MapearTipo(string? t)
    {
        var x = (t ?? "").ToUpperInvariant();
        if (x.Length == 0) return null;
        if (x.Contains("MOTO") || x.Contains("CICLOMOTOR") || x.Contains("TRICICLO")) return TipoVeiculo.Motocicleta;
        if (x.Contains("CAMINHONETE") || x.Contains("CAMIONETA") || x.Contains("UTILITARIO") || x.Contains("UTILITÁRIO")) return TipoVeiculo.Caminhonete;
        if (x.Contains("CAMINH")) return TipoVeiculo.Caminhao;
        if (x.Contains("AUTOMOVEL") || x.Contains("AUTOMÓVEL")) return TipoVeiculo.Automovel;
        return TipoVeiculo.Outro;
    }
}
