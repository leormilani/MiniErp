# MiniErp — Ordens de Serviço

Aplicação full-stack para gestão de Ordens de Serviço (OS), com validação de clientes ativos, itens de catálogo, cálculo de subtotais/totais, controlo de estoque em transações e ciclo de estados (`Orcamento` → `Aprovada` → `EmExecucao` → `Concluida`, além de `Cancelada` com estorno de estoque).

## Deploy e URLs de Produção

- **Frontend (Vercel):** [minierp-web-nine.vercel.app](https://minierp-web-nine.vercel.app)
- **Backend API (Render / Docker):** [minierp-z31c.onrender.com](https://minierp-z31c.onrender.com)
- **Endpoint de teste (OS):** [GET /api/OrdensServico](https://minierp-z31c.onrender.com/api/OrdensServico)
- **Repositório:** [github.com/leormilani/MiniErp](https://github.com/leormilani/MiniErp)
  
```[cite: 7]


### Verificações rápidas antes do *commit*
* **Conteúdo completo:** confirme que as secções restantes (`Frontend (React / Vite)`, `Testes e Validação Realizada` e `Notas Operacionais`) não foram cortadas ao colar o ficheiro[cite: 8].
* **Publicação:** guarde o `README.md`, faça `git add README.md`, `git commit` e `git push` para limpar as alterações pendentes no repositório[cite: 8].

## Arquitetura

- **Backend:** ASP.NET Core (.NET 10), Entity Framework Core, SQLite e `OrdemServicoService`, empacotado em Docker e hospedado no Render (região Oregon).
- **Frontend:** React, TypeScript e Vite, hospedado na Vercel com `VITE_API_URL` apontando para a API no Render.
- **CORS:** política `FrontendPolicy` configurada no `Program.cs` para aceitar `https://minierp-web-nine.vercel.app` e `http://localhost:5173` (com `UseHttpsRedirection()` desativado no contentor).
- **Inicialização e Seed:** no arranque da aplicação, `db.Database.Migrate()` aplica as migrações pendentes e um *seed* idempotente popula:
  - **Cliente padrão:** `Cliente Padrão` (`Ativo = true`, `Documento = "00000000000"`).
  - **Catálogo inicial:** `SRV-001` (Serviço Técnico Padrão — `150.00`, CFOP `5933`) e `PRD-001` (Peça / Insumo Padrão — `80.00`, estoque `50`, CFOP `5102`).

## Estrutura do Repositório

- `MiniErp.Api/` — API .NET, modelos (`Cliente`, `OrdemServico`, `ItemCatalogo`), contexto EF Core e `OrdemServicoService`.
- `MiniErp.Tests/` — testes automatizados de regras de negócio, transições de estado e estoque.
- `Dockerfile` — build e execução do contentor para o Render.
- `MiniErp.slnx` — solução .NET.

## Executar Localmente

### Backend (.NET)

```bash
dotnet restore
dotnet run --project MiniErp.Api
