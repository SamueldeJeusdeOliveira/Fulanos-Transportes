# Progresso / Handoff (lembrança de onde paramos)

> Atualize este arquivo ao final de cada etapa relevante. Objetivo: evitar perda de contexto.

## Última atualização
- Data: 2026-12-18
- Branch: `chore/setup-inicial-projeto` (sincronizada com `origin`)
- Estado: MVP funcional e validado; schema versionado com EF Core Migrations (inclusive em volume limpo); CI com actions Node 24 e SDK .NET GA.

## O que já existe
- Infra/Docker: `docker-compose.yml` (SQL Server 2022 + calculadora fiscal oficial) e `docker/calculadora-fiscal/Dockerfile`.
- API .NET (MVP): `src/FulanosTransportes.Domain|Application|Infrastructure|Api`.
- Persistência: `FulanosDbContext`, migration inicial `20261218105330_InitialOperacoesFrete`, `dotnet-ef` no manifesto local e startup com `MigrateAsync` (baseline automático para bancos criados antes por `EnsureCreated`).
- Testes Playwright exclusivos: `tests/playwright`.
- CI: `.github/workflows/ci.yml` (build .NET + Docker + espera de serviços + Playwright + artefato de relatório).
- Documentação: requisitos, regras, plano, matriz, riscos, limitações, ADRs 0001-0003, README.

## Validações reais executadas
- Build .NET Release: **0 avisos / 0 erros**.
- `dotnet tool run dotnet-ef migrations list`: migration inicial reconhecida.
- API local em `http://localhost:5080` com SQL Server + calculadora oficial reais: `/health` 200 após aplicar migrations (inclusive em banco legado sem `__EFMigrationsHistory`).
- Startup em database novo (`FulanosTransportesDbCiRepro2`): `/health` 200 e `__EFMigrationsHistory` com `20261218105330_InitialOperacoesFrete` — reproduziu e corrigiu a falha 4060 vista no CI.
- Playwright total: **7 passed** (execução local 2026-12-18)
  - cálculo real CT-e 57 (data vigente 2027-01-01) + persistência + consulta ✅
  - validação 400 payload inválido ✅
  - VSN-015 (data não vigente) mapeado ✅
  - VSN-022 (cClassTrib incompatível) mapeado ✅
  - 404 operação inexistente ✅
  - health ✅
  - resiliência: calculadora indisponível -> erro controlado (503/504) ✅
- CI GitHub: run `50278115070` (commit `52bad79`) **success**. Runs `50281842548`/`50282111289` falharam em `Aguardar API` por consulta de migrations antes da criação do DB em volume limpo; corrigido no commit `97b666a`. Run final `50283354692` (commit `d84f47e`) **success**.

## Evidências técnicas importantes
- Vigência tpDocs na base local (V0074/app 1.0.2): inicia em 2027-01-01; data não vigente => VSN-015.
- Endpoint fiscal usado: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- Cenário válido comprovado: tpDoc 57, cAtivSN 05, cClassTrib 000001, NCM 01012100, base 1000.00 => CBS 10 / IBS 1 / total 11.
- VSN-022 extraído de `objetos[].erros` (corrigido).
- Actions atualizadas: checkout `v7.0.1`, setup-dotnet `v6.1.0`, setup-node `v7.2.0`, upload-artifact `v7.0.2` (todas em Node 24); `dotnet-quality: ga`.

## Riscos/alertas resolvidos
- [x] Push para `origin` (autorizado e executado).
- [x] CI executado no GitHub (verde).
- [x] Avisos de Node 20 nas actions (atualizadas para Node 24).
- [x] Ausência de migrations EF Core (migration inicial + baseline implementados).
- [x] Falha de startup em database inexistente/volume limpo (`CanConnectAsync` + `MigrateAsync`).

## Riscos/alertas pendentes (transparentes)
- [ ] Histórico git anterior contém senha de exemplo hardcoded removida depois (não reescrever histórico sem autorização).
- [ ] Versão da calculadora local desatualizada vs remota (1.0.2/V0074 vs 1.7.3-a286b4b3) — pinagem/monitoramento.
- [ ] Sem auth/rate-limit (fora do MVP).
- [ ] `/health` cobre apenas liveness da API; checks dedicados de SQL Server e calculadora ainda não implementados (RF-004 parcial).
- [ ] Expandir cobertura fiscal apenas com evidência real (não assumir cClassTrib/NCM).

## Próximo passo imediato
1. CI final validado (run `50283354692` — verde).
2. Com autorização, abrir PR de `chore/setup-inicial-projeto` para `main`.
3. Avaliar, em incremento separado, health checks de dependências e atualização controlada da calculadora oficial.
