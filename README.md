# Origin Systems

> Sistema de gestão para revendas de veículos. No código, os projetos continuam com o nome interno **SystemOne** (`SystemOne.Api`, `SystemOne.Domain`...): o nome que o cliente vê é **Origin Systems**.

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

## Consulta por placa (consultadeplaca.net)

A chave da API **nunca** vai para o código nem para o GitHub. No PC de desenvolvimento, use o user-secrets:

```
dotnet user-secrets set "ConsultaPlaca:ChaveApi" "cdp_test_SUA_CHAVE" --project src/SystemOne.Api
```

- Chave de **teste** (`cdp_test_...`): só funcionam as placas `TST0001` (achada), `TST0002` (não achada) e `TST0003` (fora do ar). Não cobra.
- Chave de **produção** (`cdp_live_...`): cobra do saldo. No servidor, configure a variável de ambiente `ConsultaPlaca__ChaveApi`.
- Sem chave configurada, o botão "Consultar placa" simplesmente não aparece.
- No painel do fornecedor: limite a chave aos IPs do servidor e defina um limite de gasto diário.
