# Progresso / Handoff (lembrança de onde paramos)

> Atualize este arquivo ao final de cada etapa relevante. Objetivo: evitar perda de contexto.

## Última atualização
- Data: 2026-12-19
- Branch: `feat/auth-rate-limit-api` (API key + rate limit; PR #6 aberto, CI verde, aguardando revisão/merge)
- Estado: MVP funcional; PR #5 mesclado em `549c9ea`; autenticação por API key + rate limit implementados com health público, ADR-0006, 12 cenários Playwright locais e CI verde no PR #6.

## O que já existe
- Infra/Docker: `docker-compose.yml` (SQL Server 2022 + calculadora fiscal oficial) e `docker/calculadora-fiscal/Dockerfile` com refs pinadas por padrão.
- API .NET (MVP): `src/FulanosTransportes.Domain|Application|Infrastructure|Api`.
- Persistência: `FulanosDbContext`, migration inicial `20261218105330_InitialOperacoesFrete`, `dotnet-ef` no manifesto local e startup com `MigrateAsync` (baseline automático para bancos criados antes por `EnsureCreated`).
- Health: `/health` (liveness) e `/health/ready` (SQL Server + calculadora oficial reais, com versão da calculadora), ambos públicos.
- Segurança mínima: API key obrigatória em `/api` via header configurável e rate limit por chave/IP.
- Testes Playwright exclusivos: `tests/playwright` (12 cenários).
- CI: `.github/workflows/ci.yml` (build .NET + Docker + espera de serviços + Playwright + artefato de relatório).
- Documentação: requisitos, regras, plano, matriz, riscos, limitações, ADRs 0001-0006, README.

## Validações reais executadas
- Build .NET Release: **0 avisos / 0 erros**.
- `dotnet tool run dotnet-ef migrations list`: migration inicial reconhecida.
- API local em `http://localhost:5080` com SQL Server + calculadora oficial reais: `/health` 200 após aplicar migrations (inclusive em banco legado sem `__EFMigrationsHistory`).
- Startup em database novo (`FulanosTransportesDbCiRepro2`): `/health` 200 e `__EFMigrationsHistory` com `20261218105330_InitialOperacoesFrete` — reproduziu e corrigiu a falha 4060 vista no CI.
- Playwright total: **12 passed** (execução local 2026-12-19)
  - cálculo real CT-e 57 (data vigente `2027-01-01`) + persistência + consulta
  - validação 400 payload inválido
  - `VSN-015` (data não vigente) mapeado
  - `VSN-022` (`cClassTrib` incompatível) mapeado
  - 404 operação inexistente
  - health/liveness e readiness real
  - resiliência: calculadora indisponível → erro controlado (502/503/504) e readiness 503 com `calculadora-fiscal=Unhealthy`
  - segurança: 401 sem API key, 401 com chave inválida, health público, 429 ao exceder limite
- CI GitHub: PR #2 mesclado em `181e4ae`; run `50288728804` (merge em `main`) **success**. PR #3 mesclado em `a700236`; runs `50291497607`, `50292145088` e `50293010483` **success**. PR #4 mesclado em `404fde2`; run `50328066863` **success**. PR #5 mesclado em `549c9ea`; run `50472243852` **success**. PR #6 (`feat/auth-rate-limit-api`): runs `50475210797` e `50475216424` **success**.
- Pinagem da calculadora: imagem rebuildada com `REGIME_REGULAR_REF=1.7.3` e `SIMPLES_NACIONAL_REF=1.0.2`; `GET /api/versao` retornou `1.0.2/V0074`; `GET /api/versao/status` retornou remoto `1.7.3-a286b4b3` (sem tag equivalente no repo da API Simples Nacional).

## Evidências técnicas importantes
- Vigência tpDocs na base local (`V0074`/app `1.0.2`): inicia em `2027-01-01`; data não vigente => `VSN-015`.
- Endpoint fiscal usado: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- Cenário válido comprovado: tpDoc 57, cAtivSN 05, cClassTrib `000001`, NCM `01012100`, base `1000.00` ⇒ CBS 10 / IBS 1 / total 11.
- `VSN-022` extraído de `objetos[].erros` (corrigido).
- Actions atualizadas: checkout `v7.0.1`, setup-dotnet `v6.1.0`, setup-node `v7.2.0`, upload-artifact `v7.0.2` (todas em Node 24); `dotnet-quality: ga`.
- Readiness usa `GET /api/versao` da calculadora pelo mesmo gateway/HttpClient do cálculo; sem mock. Falha de calculadora gera 503, mas `/health` permanece 200 (liveness).
- Auth/rate limit: API key com comparação em tempo constante, config por ambiente, 401 padronizado, 429 com `Retry-After` quando aplicável; rate limit em memória por instância.

## Riscos/alertas resolvidos
- [x] Push para `origin` executado nos incrementos autorizados.
- [x] CI executado no GitHub (verde nos PRs #2-#6).
- [x] Avisos de Node 20 nas actions (atualizadas para Node 24).
- [x] Ausência de migrations EF Core (migration inicial + baseline implementados).
- [x] Falha de startup em database inexistente/volume limpo (`CanConnectAsync` + `MigrateAsync`).
- [x] RF-004 concluído: liveness separado de readiness com checks reais de SQL Server e calculadora.
- [x] R-001 mitigado por pinagem da calculadora (risco residual documentado).
- [x] R-013 mitigado no MVP por API key + rate limit (sem usuário/escopo/JWT).

## Riscos/alertas pendentes (transparentes)
- [ ] Histórico git anterior contém senha de exemplo hardcoded removida depois (não reescrever histórico sem autorização).
- [ ] Expandir cobertura fiscal apenas com evidência real (não assumir `cClassTrib`/NCM/alíquotas).
- [ ] Monitorar `1.7.3-a286b4b3` reportado como remoto da calculadora; atualizar apenas com tag/release confiável + evidência.

## Próximo passo imediato
1. Aguardar revisão/merge do PR #6 (`feat/auth-rate-limit-api`); CI já verde; merge apenas com autorização do usuário.
2. Após merge, registrar evidência/CI no handoff e no cofre (`docs/RELATORIOS/`).
3. Ampliar cobertura fiscal somente com nova evidência real (não assumir `cClassTrib`/NCM/alíquotas).
4. Manter o cofre `cofre-desenvovimento-testes/docs/PROJETOS/Fulanos-Transportes.md` sincronizado com este handoff.
