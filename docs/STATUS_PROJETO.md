# Progresso / Handoff (lembrança de onde paramos)

> Atualize este arquivo ao final de cada etapa relevante. Objetivo: evitar perda de contexto.

## Última atualização
- Data: 2026-12-18
- Branch: `chore/setup-inicial-projeto`
- Estado: MVP funcional local validado (API + integração real + persistência + testes Playwright).

## O que já existe
- Infra/Docker: `docker-compose.yml` (SQL Server 2022 + calculadora fiscal oficial) e `docker/calculadora-fiscal/Dockerfile`.
- API .NET (MVP): `src/FulanosTransportes.Domain|Application|Infrastructure|Api`.
- Testes Playwright exclusivos: `tests/playwright`.
- Documentação: requisitos, regras, plano, matriz, riscos, limitações, ADRs 0001-0003, README.

## Validações reais executadas
- Calculadora oficial local (Docker) saudável: `http://localhost:9103/health` 200.
- API local validada em `http://localhost:5080` com SQL Server local + calculadora oficial real.
- Playwright total: **7 passed** (execução local 2026-12-18)
  - cálculo real CT-e 57 (data vigente 2027-01-01) + persistência + consulta ✅
  - validação 400 payload inválido ✅
  - VSN-015 (data não vigente) mapeado ✅
  - VSN-022 (cClassTrib incompatível) mapeado ✅
  - 404 operação inexistente ✅
  - health ✅
  - resiliência: calculadora indisponível -> erro controlado (503/504) ✅

## Evidências técnicas importantes
- Vigência tpDocs na base local (V0074/app 1.0.2): inicia em 2027-01-01; data não vigente => VSN-015.
- Endpoint fiscal usado: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- Cenário válido comprovado: tpDoc 57, cAtivSN 05, cClassTrib 000001, NCM 01012100, base 1000.00 => CBS 10 / IBS 1 / total 11.
- VSN-022 extraído de `objetos[].erros` (corrigido).

## Riscos/alertas pendentes
- [ ] Push dos commits locais para `origin` (somente com autorização explícita) para validar CI no GitHub.
- [ ] CI criado (`.github/workflows/ci.yml`) mas ainda não executado no GitHub.
- [ ] Histórico git anterior contém senha de exemplo hardcoded removida depois (não reescrever histórico sem autorização).
- [ ] Versão da calculadora local desatualizada vs remota (1.0.2/V0074 vs 1.7.3-a286b4b3) — pinagem/monitoramento.
- [ ] Sem migrations EF Core (MVP usa `EnsureCreated`) e sem auth/rate limit (fora do MVP).
- [ ] Expandir cobertura fiscal apenas com evidência real (não assumir cClassTrib/NCM).

## Próximo passo imediato
1. Commitar teste de resiliência + atualização de matriz/status.
2. Com autorização, push para validar CI.
3. Se CI falhar, ajustar pipeline (ex.: versão .NET no runner).
