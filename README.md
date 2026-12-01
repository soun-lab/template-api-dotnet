# Template API

<!-- template:inicio -->

> **Template de API .NET da SoUnLab.** Este bloco some quando o init roda.
>
> **Criar uma API nova:**
>
> 1. No GitHub, **Use this template → Create a new repository** na org `soun-lab`, **privado**.
> 2. Clone e, na raiz, rode `dotnet run scripts/init.cs`. Ele pergunta o nome do repositório, o nome do produto em PascalCase (namespace e solução), o serviço do Cloud Run, o título da API e o dono do código. Depois troca os marcadores, renomeia pastas e arquivos e apaga o que é só do template (o próprio script e a workflow `template.yml`).
> 3. `dotnet build` e `dotnet test` na solução nova (o build regenera o contrato em `openapi/`), commit e push no `main`.
> 4. Crie as branches `develop` e `release` a partir do `main`.
> 5. Crie os projetos GCP/Firebase de cada ambiente e cadastre as variáveis e os secrets (tabelas abaixo) com `scripts/cadastrar-secrets.sh` do `soun-lab/.github`.
> 6. O primeiro push no `develop` publica no DEV.
>
> **O que já vem:** .NET 10 com Firestore e Firebase Auth; barreira `X-Env-Key` em DEV e HOM; acesso por endpoint (`[PublicEndpoint]`, `[AuthenticatedOnly]`, `[AdminOnly]`), negado quando falta o atributo; `/health` checando o Firestore; CORS por ambiente; erro único `{ message, errors }`; contrato OpenAPI versionado; domínio de exemplo (controller → service → repositório); `--seed` e `--grant-admin`; modo emulador; testes de arquitetura, de endpoints e no emulador (regras e repositórios); Dockerfile; workflows que chamam `soun-lab/workflows@v1`; CODEOWNERS e Dependabot.
>
> **Manter o template:** PR para o `main`. O CI roda a API (`ci.yml`) e um repositório novo gerado pelo init numa cópia (`template.yml`): nenhum marcador, chave ou projeto GCP pode sobrar, e a API gerada tem que passar no build, no contrato e nos testes. Marcadores: `template-api-dotnet`, `TemplateApi`, `template-api` e `Template API`.

<!-- template:fim -->

API .NET 10 (ASP.NET Core + Firestore + Firebase Auth) publicada no Cloud Run. O código fica em [`src/TemplateApi.Api/`](src/TemplateApi.Api/).

## Esteira (GitHub Actions)

As workflows deste repositório só chamam as esteiras de [`soun-lab/workflows`](https://github.com/soun-lab/workflows) (`@v1`).

```
feature/FT-NN ──push──► PR automático ──► develop ──push──► deploy DEV ──► PR develop → release
                                                                                │ merge
                                                                                ▼
                                          main ◄── PR release → main ◄── deploy HOM
                                            │ merge
                                            ▼
                                       deploy PROD
```

| Workflow               | Gatilho                                 | O que faz                                                                                      |
| ---------------------- | --------------------------------------- | ---------------------------------------------------------------------------------------------- |
| `auto-pr-develop.yml`  | push em `feature/**`                    | Abre (uma vez) o PR da feature para o `develop`                                                |
| `ci.yml`               | PR para `develop`, `release` ou `main`  | Build, contrato OpenAPI, testes e testes no emulador do Firestore                              |
| `deploy.yml`           | push em `develop`, `release` ou `main`  | Testes; depois imagem Docker, Cloud Run e regras/índices do Firestore no projeto do ambiente   |
| `auto-promote.yml`     | deploy com sucesso em `develop`/`release` | Abre o PR para o próximo ambiente (`develop → release`, `release → main`); o merge é manual   |

### Ambientes

| Branch    | Ambiente | Serviço do Cloud Run    | `ASPNETCORE_ENVIRONMENT` | Projeto GCP/Firebase     | Barreira `X-Env-Key` |
| --------- | -------- | ----------------------- | ------------------------ | ------------------------ | -------------------- |
| `develop` | DEV      | `template-api`          | `Development`            | `vars.GCP_PROJECT_DEV`   | `env-key-dev`        |
| `release` | HOM      | `template-api-homolog`  | `Staging`                | `vars.GCP_PROJECT_HOM`   | `env-key-hom`        |
| `main`    | PROD     | `template-api-prod`     | `Production`             | `vars.GCP_PROJECT_PROD`  | nenhuma              |

Um projeto Firebase por ambiente. Enquanto um ambiente não tiver projeto, o deploy dele é pulado (os testes rodam). `vars.GCP_PROJECT` serve de projeto único para todos os ambientes; nesse caso as regras do Firestore só são publicadas junto com PROD.

### Variáveis e secrets do repositório

Cadastre com `scripts/cadastrar-secrets.sh` do `soun-lab/.github` (pede cada valor sem mostrar na tela). Nenhum desses valores vai para arquivo.

| Nome                                             | Tipo     | Para quê                                                                         |
| ------------------------------------------------ | -------- | -------------------------------------------------------------------------------- |
| `GCP_PROJECT_DEV`, `_HOM`, `_PROD`               | variável | Id do projeto GCP/Firebase de cada ambiente                                      |
| `GCP_SA_KEY_DEV`, `_HOM`, `_PROD`                | secret   | JSON da service account de deploy de cada projeto (ou `GCP_SA_KEY` para todos)  |
| `FIREBASE_API_KEY_DEV`, `_HOM`, `_PROD`          | secret   | Chave web do Firebase de cada projeto (ou `FIREBASE_API_KEY`)                    |
| `GH_PAT`                                         | secret   | PAT classic com `repo` e `workflow`: abre os PRs automáticos                     |

No **Secret Manager** de cada projeto: `firebase-sa-key` (JSON da service account do Firebase que a API usa) e, em DEV e HOM, `env-key-dev` / `env-key-hom` (valor da `X-Env-Key`).

## Rodar local

Com o emulador (não precisa de credencial; precisa de Node 24 e Java 21):

```sh
cd tests/firestore-rules && npm ci && npm run emulators     # Firestore em 8085 e Auth em 9099; deixe rodando
# em outro terminal, na raiz:
dotnet run --project src/TemplateApi.Api --launch-profile emulador
dotnet run --project src/TemplateApi.Api --launch-profile emulador -- --seed   # dados de exemplo
```

Contra o projeto DEV na nuvem, com a service account do Firebase fora do repositório:

```sh
dotnet user-secrets --project src/TemplateApi.Api set Firebase:ProjectId <projeto-dev>
dotnet user-secrets --project src/TemplateApi.Api set Firebase:ServiceAccountKeyPath <caminho/do/json>
dotnet run --project src/TemplateApi.Api --launch-profile nuvem-dev
```

| Comando                                                              | O que faz                                                         |
| -------------------------------------------------------------------- | ----------------------------------------------------------------- |
| `dotnet build TemplateApi.slnx`                                      | Compila e regenera `openapi/TemplateApi.Api.json` (commite junto) |
| `dotnet test TemplateApi.slnx`                                       | Testes (os do emulador são pulados sem ele)                       |
| `npm run test:emulator` (em `tests/firestore-rules`)                 | Regras do Firestore no emulador                                   |
| `npm run test:repositories` (em `tests/firestore-rules`, após o build) | Repositórios de verdade no emulador                             |
| `dotnet run --project src/TemplateApi.Api -- --grant-admin <email>`  | Dá a claim `admin` a uma conta do Firebase Auth                   |

## Estrutura

```
src/TemplateApi.Api/
  Authorization/   atributos de acesso por endpoint
  Configuration/   registro de serviços, Firebase, CORS, OpenAPI, health, --seed e --grant-admin
  Controllers/     rotas /v1 (herdam de ApiControllerBase)
  Data/seed/       dados do --seed
  Exceptions/      exceções que viram 400/403/404/409
  Health/          checagem do Firestore no /health
  Middleware/      barreira X-Env-Key e autenticação do Firebase
  Models/          documentos do Firestore e DTOs
  Repositories/    acesso ao Firestore (interface + implementação)
  Services/        regras de negócio
tests/TemplateApi.Api.Tests/   xUnit: arquitetura, endpoints, middleware, health e repositórios (emulador)
tests/firestore-rules/         regras do Firestore no emulador (node --test)
openapi/                       contrato gerado no build e versionado
postman/                       coleção de exemplo (environments com chave ficam em postman/local/, fora do Git)
docs/                          decisões e documentação do produto
```

- **Acesso:** toda action declara `[PublicEndpoint]` (só leitura), `[AuthenticatedOnly]` ou `[AdminOnly]`. Sem atributo, a API responde 403 e o teste de arquitetura falha.
- **Erros:** services lançam `ValidationException`, `ForbiddenException`, `KeyNotFoundException` ou `ConflictException`; o `ApiControllerBase` responde no formato `{ message, errors }`.
- **Contrato:** mudança de DTO muda `openapi/TemplateApi.Api.json`; o CI falha se ele não for commitado. Mudança que quebra formato vai para `/v2`.
- **Firestore:** o app não acessa o banco direto (`firestore.rules` nega tudo). Índice composto novo vai em `firestore.indexes.json`.
