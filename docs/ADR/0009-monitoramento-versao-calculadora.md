# ADR-0009 - Monitoramento da versão da calculadora por assertão pinada

- Status: Aceito
- Data: 2026-12-23

## Contexto
O ADR-0005 pinou as refs da calculadora oficial (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2`; evidência local `versaoApp=1.0.2`, `versaoDb=V0074`) e o `docs/RISCOS.md` (R-001) manteve o risco residual: o status remoto reportou `1.7.3-a286b4b3` sem tag equivalente no repo da API Simples Nacional. Os testes existentes apenas exigiam versões "truthy", sem detectar drift do pin.

## Decisão
- A suíte Playwright passa a exigir, como **gate duro**, a versão pinada evidenciada:
  - `GET /health/ready` → `checks.calculadora-fiscal.data.versaoApp == 1.0.2` e `versaoDb == V0074`;
  - `GET /demo/calc/versao` → mesmos valores.
  - Valores sobrescrevíveis por ambiente (`PLAYWRIGHT_CALC_VERSAO_APP`, `PLAYWRIGHT_CALC_VERSAO_DB`) para bump controlado; CI os define explicitamente.
- O **remoto** (`GET /api/versao/status` na calculadora) é monitorado de forma **best-effort**: se o endpoint responder, o corpo deve conter a versão remota observada (`1.7.3-a286b4b3`, sobrescrevível via `PLAYWRIGHT_CALC_REMOTE_VERSION`); se estiver indisponível, o cenário é pulado (`test.skip`) em vez de bloquear o pin local. Não dependemos do shape interno do status além dessa evidência.
- Mudança de versão (local ou remota) exige decisão explícita: bump de ref no Dockerfile/compose + rebuild + atualização das expectativas/docs com nova evidência — nunca ajuste silencioso.

## Consequências
- Drift acidental do pin (ref alterada, tag movida, cache de imagem) passa a falhar na suíte/CI com mensagem clara.
- Se a Receita publicar nova versão remota, o cenário `@monitor` falha de forma visível para reavaliação do pin — comportamento intencional.
- Nenhuma regra fiscal nova é assumida: apenas a versão evidenciada é fixada.
