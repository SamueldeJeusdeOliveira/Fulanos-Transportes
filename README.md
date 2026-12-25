# Fulanos Transportes Nacionais LTDA - API de cálculo fiscal de frete (MVP)

[![ci](https://github.com/SamueldeJeusdeOliveira/Fulanos-Transportes/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/SamueldeJeusdeOliveira/Fulanos-Transportes/actions/workflows/ci.yml)

API empresarial em **.NET/ASP.NET Core** para simular operação de frete rodoviário (empresa fictícia, **Simples Nacional**) e calcular tributação CBS/IBS por integração real com a **calculadora oficial da Receita Federal (RTC Simples Nacional)**.

> Projeto técnico/educacional. Não declara conformidade fiscal/legal. Regras fiscais oficiais são as da calculadora/legislação vigente; limitações estão documentadas.

## O que o MVP entrega
- `POST /api/v1/operacoes-frete/calcular-tributacao`
  - Recebe operação de frete + parâmetros fiscais explícitos
  - Chama calculadora oficial (`/api/calculadora/observabilidade/simples-nacional/nao-assistido`)
  - Persiste operação e resultado no SQL Server
  - Retorna resultado normalizado + erros rastreáveis
- `GET /api/v1/operacoes-frete/{id}` - consulta operação persistida
- `GET /health` - liveness da API (sem consultar dependências)
- `GET /health/ready` - readiness real de SQL Server e calculadora oficial (200 saudável; 503 degradado/indisponível, com versão da calculadora)

## Stack
- .NET 11 / ASP.NET Core Web API
- SQL Server 2022 (Docker)
- Calculadora oficial Receita Federal `calculadora-rtc-simples-nacional` (Docker, perfil offline)
- Testes automatizados: **Playwright + TypeScript** (exclusivo)

## Arquitetura

```mermaid
flowchart LR
  C["Cliente / Demo HTML (/demo)"] -->|HTTP + X-Api-Key| API["ASP.NET Core API (.NET 11)"]
  PW["Playwright + TypeScript (25 cenários)"] -->|APIRequestContext| API
  API --> SQL["SQL Server 2022 (Operações + Auditoria)"]
  API --> REDIS["Redis (Rate Limit distribuído)"]
  API --> CALC["Calculadora Oficial RF (Simples Nacional, pinada)"]
```

## Decisões arquiteturais (ADRs)
- [ADR-0001](docs/ADR/0001-escopo-cte-simples-nacional.md) — Escopo CT-e 57 / Simples Nacional
- [ADR-0002](docs/ADR/0002-stack-dotnet-sqlserver-docker.md) — Stack .NET + SQL Server + Docker
- [ADR-0003](docs/ADR/0003-playwright-exclusivo-testes.md) — Playwright + TypeScript como suíte exclusiva
- [ADR-0004](docs/ADR/0004-liveness-readiness.md) — Separação de liveness (`/health`) e readiness (`/health/ready`)
- [ADR-0005](docs/ADR/0005-pinagem-calculadora-oficial.md) — Pinagem de refs da calculadora oficial
- [ADR-0006](docs/ADR/0006-auth-rate-limit.md) — Autenticação por API Key e rate limit no MVP
- [ADR-0007](docs/ADR/0007-rate-limit-redis-hash.md) — Rate limit distribuído em Redis com hash
- [ADR-0008](docs/ADR/0008-auth-por-cliente.md) — Auth por cliente com escopos, rotação e expiração
- [ADR-0009](docs/ADR/0009-monitoramento-versao-calculadora.md) — Monitoramento da versão remota da calculadora
- [ADR-0010](docs/ADR/0010-auditoria-persistida.md) — Auditoria de decisões de auth persistida em banco

## Documentação
- `docs/AVALIACAO_PORTFOLIO.md` (avaliação técnica, competências demonstradas e perguntas de entrevista)
- `docs/POLITICA_RETENCAO_AUDITORIA_LGPD.md` (política de retenção e privacidade da auditoria de auth)
- `docs/evidencias/README.md` (evidências reais de CI e validação local)
- `docs/LIMITACOES_INTEGRACAO_CALCULADORA_RF.md` (limitações observadas + mitigação)
- `docs/REQUISITOS.md`
- `docs/REGRAS_NEGOCIO.md`
- `docs/PLANO_TESTES.md`
- `docs/MATRIZ_RASTREABILIDADE.md`
- `docs/RISCOS.md`
- `docs/STATUS_PROJETO.md` (handoff/progresso)
- `docs/ADR/` (decisões)

## Testar a API rapidamente pelo navegador (HTML)
Se você só quer rodar o projeto e testar os endpoints sem digitar comandos:

1. Baixe ou clone o repositório e extraia em **qualquer pasta** (inclusive caminhos com espaços).
2. Certifique-se de ter instalados no **Windows**:
   - **Docker Desktop** (iniciado antes de rodar o executável, caso esteja instalado fora do caminho padrão)
   - **.NET SDK 11+**
   - **PowerShell 5.1+** (já vem no Windows)
   - Conexão com a **internet na primeira execução** (para baixar imagens Docker e pacotes NuGet)
3. Dê **clique duplo em `Testar-API.cmd`** na raiz do projeto.
   - Se o Windows exibir um aviso de segurança por ter baixado o ZIP da internet, confirme **Executar mesmo assim**.
   - O script chama `docs/demo/verificar-requisitos.ps1` para validar a máquina automaticamente. Se houver algum `[FAIL]`, ele para e explica o que corrigir.
   - Se tudo estiver OK, ele sobe SQL Server, Redis e a calculadora fiscal, compila e inicia a API em `http://localhost:5080` e abre **`http://localhost:5080/demo`** no navegador.
4. Na página HTML aberta no navegador, você pode testar as principais requisições com um clique:
   - **Configuração:** ajuste o header (`X-Api-Key`), a chave de API (padrão local `dev-local-api-key`) e acompanhe o `ID da última operação`.
   - **Saúde e dependências:** `/health`, `/health/ready`, `calc /api/versao` e `/openapi/v1.json`.
   - **Cálculo e consulta:** `POST cálculo válido`, `POST payload inválido`, `POST VSN-015`, `POST VSN-022`, `GET última operação` e `GET inexistente`.
   - **Segurança:** sem chave (`401`), chave inválida (`401`) e esgotar rate limit (`429`, até 61 requisições).
5. Ao terminar, volte à janela do terminal e pressione **Enter** para encerrar a API (os containers Docker continuam no ar; para pará-los, rode `docker compose down`).

> **Observações para evitar problemas:** o launcher funciona em qualquer pasta no Windows, mas evite caminhos muito longos (> 260 caracteres) pois podem causar erro no `dotnet build`. Se o arquivo `.env` não existir, o script usa valores padrão de desenvolvimento automaticamente.

## Pré-requisitos
- Docker Desktop / Docker Engine + Compose
- .NET SDK 11+
- Node.js 22+ / npm

## Subir dependências (SQL Server + calculadora oficial)
1. Copie `.env.example` para `.env` e ajuste a senha do SQL Server.
2. (Opcional, controlado) Ajuste as refs da calculadora oficial no `.env`:
   - `REGIME_REGULAR_REF` (default `1.7.3`) — scripts Flyway/base SQLite.
   - `SIMPLES_NACIONAL_REF` (default `1.0.2`) — API Simples Nacional.
   Use tag/commit conhecido; mudanças exigem rebuild e validação Playwright/CI.
3. Suba os serviços:

```powershell
docker compose up -d --build
```

Serviços:
- SQL Server: `localhost:1433`
- Calculadora fiscal: `http://localhost:8082` (métricas/health: `http://localhost:9103`)

## Rodar a API localmente
Use a mesma senha do `.env` na connection string e defina a chave de API (obrigatória para endpoints `/api`):

```powershell
$env:ASPNETCORE_URLS='http://localhost:5080'
$env:ConnectionStrings__SqlServer='Server=localhost,1433;Database=FulanosTransportesDb;User Id=sa;Password=SUA_SENHA_FORTE;TrustServerCertificate=True;Encrypt=False;'
$env:CalculadoraFiscal__BaseUrl='http://localhost:8082'
$env:Security__ApiKeyHeader='X-Api-Key'
$env:Security__ApiKey='SUA_CHAVE_LOCAL'
$env:Security__RateLimitPermitLimit='60'
$env:Security__RateLimitWindowSeconds='30'
dotnet run --project src/FulanosTransportes.Api/FulanosTransportes.Api.csproj -c Release --no-launch-profile
```

> O schema é aplicado automaticamente na subida da API com EF Core Migrations (`MigrateAsync`). Bancos criados antes dessa mudança recebem um baseline compatível. Para inspecionar/versionar o schema localmente: `dotnet tool restore` e `dotnet tool run dotnet-ef migrations list --project src/FulanosTransportes.Infrastructure/FulanosTransportes.Infrastructure.csproj --startup-project src/FulanosTransportes.Api/FulanosTransportes.Api.csproj`.

## Testes (Playwright + TypeScript)
Com a API rodando e os containers up, exporte `API_KEY` com o mesmo valor de `Security__ApiKey` (a suíte envia o header `X-Api-Key`):

```powershell
$env:API_KEY_HEADER='X-Api-Key'
$env:API_KEY='SUA_CHAVE_LOCAL'
cd tests/playwright
npm install
npx playwright test
```

Tags úteis:
- `npx playwright test --grep @smoke`
- `npx playwright test --grep @integration-real`
- `npx playwright test --grep @negative`
- `npx playwright test --grep @security`

## Exemplo de payload (CT-e 57 / Simples Nacional / data vigente)
> Os valores de `aliquotasEfetivas` e classificação são **informados explicitamente** no MVP (sem inventar regra fiscal). O exemplo abaixo foi validado tecnicamente no ambiente local.

```json
{
  "operacaoIdExterno": "frete-001",
  "dataOperacao": "2027-01-01",
  "cClassTrib": "000001",
  "ncm": "01012100",
  "baseCalculo": 1000.00,
  "valorImpostoSeletivo": 0.00,
  "cliente": { "nome": "Cliente Teste LTDA", "documento": "12345678000199" },
  "origem": { "uf": "SP", "municipio": "Sao Paulo" },
  "destino": { "uf": "RJ", "municipio": "Rio de Janeiro" },
  "aliquotasEfetivas": {
    "fatorR": false,
    "impedimentoSublimite": false,
    "anexoI": { "pCbsSn": "1.0000", "pIbsSn": "0.1000" },
    "anexoII": { "pCbsSn": "1.0000", "pIbsSn": "0.1000" },
    "anexoIII": { "pCbsSn": "1.0000", "pIbsSn": "0.1000", "semRedistribuicaoIss": { "pCbsSn": "1.0000", "pIbsSn": "0.1000" } },
    "anexoIV": { "pCbsSn": "1.0000", "pIbsSn": "0.1000", "semRedistribuicaoIss": { "pCbsSn": "1.0000", "pIbsSn": "0.1000" } },
    "anexoV": { "pCbsSn": "1.0000", "pIbsSn": "0.1000", "semRedistribuicaoIss": { "pCbsSn": "1.0000", "pIbsSn": "0.1000" } }
  }
}
```

## Observações importantes
- Endpoints `/api` exigem API key (`X-Api-Key` por padrão, configurável); `/health` e `/health/ready` permanecem públicos para sondas/CI.
- A calculadora oficial é buildada com refs pinadas por padrão (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2`), configuráveis via `.env`/build args para atualização controlada.
- A versão observada da calculadora pode diferir do status remoto reportado por `/api/versao/status`; trate como evidência operacional e registre no handoff/risco ao atualizar refs.
- A vigência de tpDocs no cálculo local observada começa em `2027-01-01`; datas não vigentes podem retornar `VSN-015`.
- Erros/limitações e mitigação: ver `docs/LIMITACOES_INTEGRACAO_CALCULADORA_RF.md`.
