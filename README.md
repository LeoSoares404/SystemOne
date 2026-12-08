# SystemOne

Sistema de gestão para revendas de veículos (estoque, vendas, contratos e financeiro), multi-tenant.

## Estrutura

```
SystemOne.slnx
src/
  SystemOne.Domain/          Entidades e regras (não depende de nada)
  SystemOne.Infrastructure/  Banco de dados (EF Core + PostgreSQL), multi-tenant
  SystemOne.Api/             API REST (ASP.NET Core)
tests/
  SystemOne.Tests/           Testes automatizados
docs/
  DECISOES.md                Registro das decisões do projeto
```

## Pré-requisitos
- .NET SDK 10
- PostgreSQL 16 rodando em `localhost:5432`

## Rodando pela primeira vez

1. Ajuste usuário/senha do PostgreSQL em `src/SystemOne.Api/appsettings.Development.json`.

2. Na pasta raiz do projeto:
   ```bash
   dotnet restore
   dotnet build
   dotnet test
   ```

3. Instale a ferramenta de migrations (uma vez só no PC):
   ```bash
   dotnet tool install --global dotnet-ef
   ```

4. Crie a primeira migration e o banco:
   ```bash
   dotnet ef migrations add Inicial -p src/SystemOne.Infrastructure -s src/SystemOne.Api -o Data/Migrations
   dotnet ef database update -p src/SystemOne.Infrastructure -s src/SystemOne.Api
   ```

5. Suba a API:
   ```bash
   dotnet run --project src/SystemOne.Api
   ```
   Acesse **http://localhost:5171** (tela de login).

   Na primeira execução em desenvolvimento, o sistema cria:
   - **Administrador da plataforma:** `admin@systemone.dev` / `Admin@123` (cria lojas e donos)
   - **Dono da loja de teste:** `dono@castelo.dev` / `Castelo@123`

## Front-end
Fica em `src/SystemOne.Api/wwwroot` (HTML + Bootstrap + JavaScript) e é servido pela própria API.
