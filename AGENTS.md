# AGENTS.md — FinanMap Back-End

Guia de orientação para agentes de IA que atuarem no repositório `FinanMap-Back-End`. Todo o material (código, comentários, commits, specs e mensagens de usuário) está em **português (pt-BR)**.

## Visão geral e stack

API REST de gestão de finanças pessoais em **.NET 9 (Minimal APIs)**, **MongoDB** (`MongoDB.Driver 3.x`), **JWT Bearer**, **MediatR**, **Mapster**, **Scrutor**, **Scalar** (OpenAPI em Development), **Resend** (envio de e-mails) e **xUnit** para testes.

- **API (produção):** https://api.devmoreno.com.br/api/
- **Solução:** `Modulos/GerenciamentoMensal/FinancasPessoais.sln`
- **Dockerfile:** `Modulos/GerenciamentoMensal/WebApi/Dockerfile` *(build context obrigatório: `Modulos/GerenciamentoMensal`)*

## Mapa rápido da solução

| Projeto | Papel |
|---|---|
| `WebApi` | Minimal APIs (`Controllers/*.cs`), CORS, autenticação JWT, interceptors (`UsuarioLogado`), health checks (`GET /healthcheck`) e jobs hospedados (`CustoFixoLembreteBackgroundService.cs`) |
| `Application` | Casos de uso, serviços, DTOs, handlers MediatR e geradores de HTML de e-mail (`Application/Email/Htmls/`) |
| `Domain` | Entidades, regras de domínio puras, enums e interfaces de repositório |
| `Infra.data` | Persistência MongoDB (`Mongo/Config/MongoConfig.cs`, `Mongo/Mappings/`), JWT, cache (`Cached*Repository`) e envio via Resend |
| `SharedDomain` | Entidades base, Result Pattern, validação e exceções compartilhadas |
| `Tests` | Testes automatizados xUnit (`dotnet test`) |

- **Organização por domínio** (`Application/<Dominio>`, `Domain/<Dominio>`): `Login`, `Despesa`, `Categoria`, `CustoFixo`, `CompraPlanejada`, `Investimento`, `Rendimento`, `MetaFinanceira`, `Compartilhamento`, `Dashboard`, `Usuario`.
- **Previews estáticos de e-mail:** `Template-emails/`.
- **Specs e decisões:** `.specs/` (`STATE.md` e subpastas por feature/bug). Consulte antes de alterar regras existentes.
- **Skill de e-mails:** `.agents/skills/finanmap-emails/SKILL.md` (leia sempre antes de mexer em `Application/Email/Htmls/` ou `Template-emails/`).

## Comandos principais e CI

Os workflows do GitHub Actions (`.github/workflows/tests.yml` em PRs para `main`, `.github/workflows/publish-docker.yml` em push para `main`) executam:

```powershell
dotnet restore Modulos/GerenciamentoMensal/FinancasPessoais.sln
dotnet build Modulos/GerenciamentoMensal/FinancasPessoais.sln -c Release
dotnet test Modulos/GerenciamentoMensal/FinancasPessoais.sln -c Release --no-build
```

Para rodar localmente sem Docker:

```powershell
dotnet run --project Modulos/GerenciamentoMensal/WebApi
```

> Em desenvolvimento local sem Docker, configure *user secrets* (`UserSecretsId` no `WebApi.csproj`) ou variáveis de ambiente — `appsettings.json` está praticamente vazio e **variáveis são lidas via `Environment.GetEnvironmentVariable` sem fallback** (qualquer variável ausente derruba o startup).

## Variáveis de ambiente

| Variável | Observação |
|---|---|
| `MONGO_URL` | String de conexão MongoDB; **o nome do database é fixo `"FinanMap"`** (a variável `MONGO_DATABASE` do `docker-compose` não é lida pela API) |
| `JWT_KEY` / `JWT_ISSUER` / `JWT_AUDIENCE` | Assinatura e validação do JWT (`ClockSkew = TimeSpan.Zero` em `WebApi/Program.cs`) |
| `RESEND_API_KEY` / `RESEND_FROM_EMAIL` | Envio de e-mails transacionais (código de login e lembretes de custo fixo) |
| `FRONT_END_URLS` | CORS; **origens separadas por `&`** (nunca vírgula) |

## Convenções e armadilhas obrigatórias

1. **Minimal APIs, não MVC Controllers:** endpoints ficam em classes estáticas `Map*Endpoints` dentro de `WebApi/Controllers/` (ex.: `Login.cs` mapeia `/api/login`).
2. **Autenticação sem senha:** login exclusivo por código enviado por e-mail via Resend (`CodigoLoginMapping.cs`), validado em `POST /api/login/validate-code` com emissão de JWT + refresh token (`POST /api/login/refresh`).
3. **Autorização de dados e ownership (`UsuarioLogado`):**
   - Dados financeiros compartilháveis usam `UsuarioLogado.IdContextoDados` (pode refletir o proprietário selecionado via cabeçalho `X-Proprietario-Id` quando há compartilhamento válido e permissão compatível).
   - Preferências pessoais da conta (`/api/usuarios/configuracoes/*`, avatar) usam sempre `UsuarioLogado.Id` (usuário autenticado), ignorando `X-Proprietario-Id` (`AD-002`).
4. **E-mails transacionais e `WebUtility.HtmlEncode`:** siga integralmente `.agents/skills/finanmap-emails/SKILL.md` (projeto Stitch `10790557266683399307`, Direção 6). Em testes xUnit de HTML com acentos pt-BR codificados via `WebUtility.HtmlEncode`, use `WebUtility.HtmlDecode(html)` para validar texto visível e o HTML bruto para validar escape de tags (`&lt;script&gt;`). Ao substituir placeholders com `.Replace(...)`, substitua todos os placeholders internos antes de dados fornecidos pelo usuário.
5. **Segredos nunca no repositório:** nunca commite credenciais nem ecoe valores de variáveis sensíveis nos logs ou relatos.
6. **Valide sempre com os mesmos comandos do CI** (`dotnet build -c Release` e `dotnet test -c Release --no-build`) antes de abrir PR.
