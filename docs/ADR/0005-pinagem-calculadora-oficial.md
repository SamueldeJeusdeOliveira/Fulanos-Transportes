# ADR-0005 - Pinagem da calculadora oficial para build reproduzivel

- Status: Aceito
- Data: 2026-12-18

## Contexto
O `docker/calculadora-fiscal/Dockerfile` clonava os repositórios oficiais da Receita Federal/SERPRO usando a branch padrão (`--depth 1` sem ref fixa). Isso tornava o build não reproduzível e podia mudar a versão da base/artefato sem evidência.

Evidência anterior (2026-12-17/18): calculadora local `versaoApp=1.0.2`, `versaoDb=V0074`; status remoto reportou `1.7.3-a286b4b3` como atualização de aplicação disponível.

## Decisão
- Pinar o repositório `calculadora-rtc-regime-regular` (scripts Flyway/base SQLite) na tag `1.7.3` por padrão.
- Pinar o repositório `calculadora-rtc-simples-nacional` (API/serviço) na tag `1.0.2` por padrão (última tag disponível no repositório no momento da decisão).
- Expor as refs como build args (`REGIME_REGULAR_REF`, `SIMPLES_NACIONAL_REF`) no Dockerfile e no `docker-compose.yml`, com defaults explícitos.
- Permitir override controlado por `.env`/ambiente, sem commitar `.env`.

## Consequências
- Builds ficam reproduzíveis por padrão.
- Atualizações passam a ser uma decisão explícita (bump de ref + validação Playwright/CI + atualização de docs).
- A versão do app pode permanecer em `1.0.2` enquanto não houver tag/release nova no repositório da API Simples Nacional; o risco residual fica documentado em `docs/RISCOS.md` e `docs/LIMITACOES_INTEGRACAO_CALCULADORA_RF.md`.
- O rebuild da imagem é necessário para aplicar novas refs.
