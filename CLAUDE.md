# Template API

API .NET 10 (ASP.NET Core + Firestore + Firebase Auth) no Cloud Run. Ver o README para esteira, ambientes e como rodar.

## Convenções do repositório

- Sempre responder em português do Brasil.
- Fluxo: `feature/FT-<n>_descricao` → `develop` (DEV) → `release` (HOM) → `main` (PROD). Nunca commitar direto em `develop`, `release` ou `main`.
- Commits em Conventional Commits (`feat:`, `fix:`, `chore:`, `docs:`, `test:`, `ci:`).
- Camadas: controller (só HTTP, herda de `ApiControllerBase`) → service (regra, lança as exceções de `Exceptions/`) → repositório (Firestore, sempre atrás de uma interface).
- Toda action declara `[PublicEndpoint]` (só GET), `[AuthenticatedOnly]` ou `[AdminOnly]`. Rotas em `/v1/...`.
- Erro sempre no formato `ErrorResponse` (`{ message, errors }`), mensagens em português para o usuário final.
- Mudou DTO ou rota: rode `dotnet build` e commite `openapi/TemplateApi.Api.json` junto. Quebra de formato vai para `/v2`.
- Coleção nova no Firestore: caminho em `tests/firestore-rules/rules.test.js`; consulta com índice composto: entrada em `firestore.indexes.json`.
- Testes em `tests/TemplateApi.Api.Tests/` espelhando as pastas de `src/`. Endpoints pelo `TestApi` (API em memória com repositórios em memória e tokens falsos); repositórios com `[EmulatorFact]`.
- Nenhuma chave, token, service account ou id de projeto GCP em arquivo. Projeto vem de `vars.GCP_PROJECT_*`; local usa o emulador (`demo-api`) ou `dotnet user-secrets`.
- Antes de dizer que terminou: `dotnet build TemplateApi.slnx` e `dotnet test TemplateApi.slnx`.
