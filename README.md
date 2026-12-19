# MiniErp (.NET 10)

Backend de Mini-ERP em **.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core + SQLite** e testes unitários com **xUnit**, com foco em ordens de serviço, controle atómico de estoque e estorno.

## Arquitetura e stack

- **API:** `MiniErp.Api` (.NET 10, controllers REST para clientes, catálogo e ordens de serviço)
- **Persistência:** `AppDbContext` com SQLite e conversão de `decimal` para `string` para preservar precisão
- **Regras de negócio:** `OrdemServicoService` com retorno `(bool Ok, string? Erro, OrdemServico? Ordem)` e transações
- **Testes:** `MiniErp.Tests` com `xUnit` e SQLite em memória (`DataSource=:memory:`)

## Fluxo de status da Ordem de Serviço

`Orcamento` → `Aprovada` → `EmExecucao` → `Concluida` (ou `Cancelada`)

- **Aprovar:** valida saldo, baixa estoque apenas de itens do tipo `Produto` em transação e marca `EstoqueBaixado`
- **Executar / Concluir:** avança o ciclo operacional e registra `ConcluidaEm`
- **Cancelar:** bloqueia cancelamento após `Concluida` e estorna o estoque dos produtos baixados

## Endpoints principais (`api/OrdensServico`)

- `GET /api/OrdensServico`
- `GET /api/OrdensServico/{id}`
- `POST /api/OrdensServico`
- `POST /api/OrdensServico/{id}/aprovar`
- `POST /api/OrdensServico/{id}/executar`
- `POST /api/OrdensServico/{id}/concluir`
- `POST /api/OrdensServico/{id}/cancelar`

## Como rodar e testar

```powershell
dotnet test .\MiniErp.Tests\MiniErp.Tests.csproj
dotnet run --project .\MiniErp.Api\MiniErp.Api.csproj
