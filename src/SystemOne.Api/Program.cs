using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using SystemOne.Api.Arquivos;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Lojas;
using SystemOne.Api.Controllers;
using SystemOne.Api.Tenancy;
using SystemOne.Domain.Usuarios;
using SystemOne.Infrastructure;
using SystemOne.Infrastructure.Arquivos;
using SystemOne.Infrastructure.Tenancy;

var builder = WebApplication.CreateBuilder(args);

// ===== Serviços =====
builder.Services.AddControllers()
    // Enums trafegam como texto no JSON ("Consignado" em vez de 2).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // Erros de validação com mensagens em português, sem detalhes técnicos.
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = RespostaDeValidacao.Criar);
builder.Services.AddOpenApi();

// Multi-tenant: a loja da requisição vem do usuário logado.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ILojaAtual, LojaAtualDoUsuario>();

// Banco de dados (PostgreSQL + EF Core).
builder.Services.AddInfrastructure(builder.Configuration);

// ----- Autenticação (JWT dentro de cookie HttpOnly) -----
var jwt = builder.Configuration.GetSection(JwtOptions.Secao).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Chave.Length < 32)
    throw new InvalidOperationException("Configure 'Jwt:Chave' com pelo menos 32 caracteres.");

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Secao));
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<AcessoAtual>();
builder.Services.AddScoped<CriacaoDeLoja>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // mantém os nomes das claims como foram gravadas
        options.TokenValidationParameters = TokenService.ParametrosValidacao(jwt);

        // O token não vem no header "Authorization", vem no cookie.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (ctx.Request.Cookies.TryGetValue(Program.CookieAuth, out var token))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ----- Arquivos (documentos, fotos) -----
// Em desenvolvimento ficam na pasta "dados-arquivos" do projeto da API (fora do Git e fora do wwwroot,
// então não são públicos). Em produção, outra implementação de IArmazenamentoArquivos (storage na nuvem).
var pastaArquivos = builder.Configuration["Arquivos:PastaLocal"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "dados-arquivos");
builder.Services.AddSingleton<IArmazenamentoArquivos>(new ArmazenamentoLocal(pastaArquivos));
builder.Services.AddScoped<ArquivoService>();
builder.Services.AddScoped<SystemOne.Api.Financeiro.SincronizadorFinanceiro>();

// ----- Tabela FIPE (consulta externa com cache) -----
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient(FipeController.NomeHttpClient, http =>
{
    http.BaseAddress = new Uri("https://parallelum.com.br/fipe/api/v1/");
    http.Timeout = TimeSpan.FromSeconds(10);
});

// ----- Consulta de placa (consultadeplaca.net). Chave em ConsultaPlaca:ChaveApi, nunca no código -----
builder.Services.AddHttpClient<SystemOne.Api.Placas.ServicoConsultaPlaca>(http =>
{
    http.BaseAddress = new Uri("https://consultadeplaca.net/api/v1/");
    http.Timeout = TimeSpan.FromSeconds(30); // a documentação pede 30 s: a consulta pode levar alguns segundos
});

// ----- Proteção contra força bruta no login: 5 tentativas por minuto por IP -----
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(Program.PoliticaLogin, ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// ===== Pipeline =====
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();   // documento da API em /openapi/v1.json
    await DadosIniciaisDev.AplicarAsync(app.Services);
}
else
{
    app.UseHttpsRedirection();
}

// Toda loja com a empresa principal e nada sem empresa (veículos, vendas, contas)
await SystemOne.Api.Lojas.EmpresasDaLoja.AjustarAsync(app.Services);

// Front-end (HTML/JS/CSS) servido pela própria API a partir da pasta wwwroot.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // "no-cache" NÃO quer dizer "não guardar": o navegador guarda, mas pergunta ao servidor
    // a cada acesso se o arquivo mudou (resposta 304 = "não mudou", bem rápida).
    // Assim toda atualização do sistema aparece na hora, sem precisar de Ctrl+F5.
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Endpoint simples pra saber se a API está no ar (usado no monitoramento depois).
app.MapGet("/health", () => Results.Ok(new { status = "ok", horario = DateTime.UtcNow }));

app.Run();

public partial class Program
{
    public const string CookieAuth = "systemone_auth";
    public const string PoliticaLogin = "login";
}
