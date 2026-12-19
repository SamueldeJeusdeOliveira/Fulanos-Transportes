# Progresso / Handoff (lembrança de onde paramos)

> Atualize este arquivo ao final de cada etapa relevante. Objetivo: evitar perda de contexto.

## Última atualização
- Data: 2026-12-18
- Branch: `docs/registrar-merge-pr3` (documentação após merge do PR #3 em `main`)
- Estado: MVP funcional e validado; schema versionado com EF Core Migrations (inclusive em volume limpo); CI com actions Node 24 e SDK .NET GA; RF-004 concluído com liveness e readiness de dependências reais.

## O que já existe
- Infra/Docker: `docker-compose.yml` (SQL Server 2022 + calculadora fiscal oficial) e `docker/calculadora-fiscal/Dockerfile`.
- API .NET (MVP): `src/FulanosTransportes.Domain|Application|Infrastructure|Api`.
- Persistência: `FulanosDbContext`, migration inicial `20261218105330_InitialOperacoesFrete`, `dotnet-ef` no manifesto local e startup com `MigrateAsync` (baseline automático para bancos criados antes por `EnsureCreated`).
- Health: `/health` (liveness) e `/health/ready` (SQL Server + calculadora oficial reais, com versão da calculadora).
- Testes Playwright exclusivos: `tests/playwright`.
- CI: `.github/workflows/ci.yml` (build .NET + Docker + espera de serviços + Playwright + artefato de relatório).
- Documentação: requisitos, regras, plano, matriz, riscos, limitações, ADRs 0001-0004, README.

## Validações reais executadas
- Build .NET Release: **0 avisos / 0 erros**.
- dotnet tool run dotnet-ef migrations list: migration inicial reconhecida.
- API local em http://localhost:5080 com SQL Server + calculadora oficial reais: /health 200 após aplicar migrations (inclusive em banco legado sem __EFMigrationsHistory).
- Startup em database novo (FulanosTransportesDbCiRepro2): /health 200 e __EFMigrationsHistory com 20261218105330_InitialOperacoesFrete - reproduziu e corrigiu a falha 4060 vista no CI.
- Playwright total: **8 passed** (execução local 2026-12-18 e revalidação 2026-12-19 após pinagem/rebuild da calculadora)
  - cálculo real CT-e 57 (data vigente 2027-01-01) + persistência + consulta
  - validação 400 payload inválido
  - VSN-015 (data não vigente) mapeado
  - VSN-022 (cClassTrib incompatível) mapeado
  - 404 operação inexistente
  - health/liveness
  - readiness: /health/ready 200 com sqlserver, calculadora-fiscal, ersaoApp e ersaoDb reais
  - resiliência: calculadora indisponível -> erro controlado (503/504) e readiness 503 com calculadora-fiscal=Unhealthy
- CI GitHub: PR #2 mesclado em 181e4ae; run 50288728804 (merge em main) **success**. PR #3 mesclado em 700236; runs 50291497607 (commit 6d661e2), 50292145088 (commit 91b95e6) e 50293010483 (merge em main) **success**. PR #4 mesclado em 404fde2; run 50328066863 (merge em main) **success**.
- Pinagem da calculadora (2026-12-19): imagem rebuildada com REGIME_REGULAR_REF=1.7.3 e SIMPLES_NACIONAL_REF=1.0.2; GET /api/versao retornou 1.0.2/V0074; GET /api/versao/status retornou remoto 1.7.3-a286b4b3 (sem tag equivalente no repo da API Simples Nacional).

## Evidências técnicas importantes
- Vigência tpDocs na base local (V0074/app 1.0.2): inicia em 2027-01-01; data não vigente => VSN-015.
- Endpoint fiscal usado: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- Cenário válido comprovado: tpDoc 57, cAtivSN 05, cClassTrib 000001, NCM 01012100, base 1000.00 => CBS 10 / IBS 1 / total 11.
- VSN-022 extraído de `objetos[].erros` (corrigido).
- Actions atualizadas: checkout `v7.0.1`, setup-dotnet `v6.1.0`, setup-node `v7.2.0`, upload-artifact `v7.0.2` (todas em Node 24); `dotnet-quality: ga`.
- Readiness usa `GET /api/versao` da calculadora pelo mesmo gateway/HttpClient do cálculo; sem mock. Falha de calculadora gera 503, mas `/health` permanece 200 (liveness).

## Riscos/alertas resolvidos
- [x] Push para `origin` (autorizado e executado no incremento anterior).
- [x] CI executado no GitHub (verde).
- [x] Avisos de Node 20 nas actions (atualizadas para Node 24).
- [x] Ausência de migrations EF Core (migration inicial + baseline implementados).
- [x] Falha de startup em database inexistente/volume limpo (`CanConnectAsync` + `MigrateAsync`).
- [x] RF-004 parcial: liveness separado de readiness com checks reais de SQL Server e calculadora.

## Riscos/alertas pendentes (transparentes)
- [ ] Histórico git anterior contém senha de exemplo hardcoded removida depois (não reescrever histórico sem autorização).
- [x] Versão da calculadora oficial pinada para build reproduzível (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2` por padrão; override controlado via `.env`/build args). Risco residual: app remoto reportado como `1.7.3-a286b4b3`, mas sem tag equivalente no repositório da API Simples Nacional no momento.
- [ ] Sem auth/rate-limit (fora do MVP).
- [ ] Expandir cobertura fiscal apenas com evidência real (não assumir cClassTrib/NCM).

## Próximo passo imediato
1. Aguardar CI verde do PR #5 (chore/pinar-calculadora-oficial -> main) e revisão/merge do usuário.
2. Após merge, registrar evidência/CI no handoff e no cofre (docs/RELATORIOS/).
3. Avaliar auth/rate-limit em incremento separado (fora do MVP).
4. Manter o cofre cofre-desenvovimento-testes/docs/PROJETOS/Fulanos-Transportes.md sincronizado com este handoff.




