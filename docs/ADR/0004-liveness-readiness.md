# ADR-0004 — Saúde da API separada de dependências

- Status: Aceito
- Data: 2026-12-18

## Decisão
Manter `GET /health` como **liveness** da API (sem consultar SQL Server nem calculadora) e expor `GET /health/ready` como **readiness** com checks reais de:

- SQL Server (`CanConnectAsync` via `FulanosDbContext`);
- calculadora oficial (`GET /api/versao` pelo gateway real já configurado).

`GET /health/ready` responde `200` quando todos os checks estão saudáveis e `503` quando qualquer um está `Degraded` ou `Unhealthy`, com status por dependência e `versaoApp`/`versaoDb`.

## Motivação
Incluir dependências externas no liveness transformaria indisponibilidade da calculadora em falha de restart da própria API. Além disso, o MVP já falha no startup se o SQL Server não estiver acessível (migrations), então o check de SQL no readiness cobre indisponibilidade ocorrida após a subida.

## Consequências
- `/health` continua adequado para sondas de liveness e para o helper de espera da suíte Playwright.
- `/health/ready` é usado por testes de integração real e pelo CI como evidência de dependências prontas.
- Nenhum mock substitui a calculadora: o check usa o mesmo `HttpClient` configurado para o cálculo fiscal.
