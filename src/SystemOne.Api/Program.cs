using SystemOne.Api.Tenancy;
using SystemOne.Infrastructure;
using SystemOne.Infrastructure.Tenancy;

var builder = WebApplication.CreateBuilder(args);

// ===== Serviços =====
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Multi-tenant: a loja da requisição vem do usuário logado.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ILojaAtual, LojaAtualDoUsuario>();

// Banco de dados (PostgreSQL + EF Core).
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// ===== Pipeline =====
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();   // documento da API em /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Endpoint simples pra saber se a API está no ar (usado no monitoramento depois).
app.MapGet("/health", () => Results.Ok(new { status = "ok", horario = DateTime.UtcNow }));

app.Run();
