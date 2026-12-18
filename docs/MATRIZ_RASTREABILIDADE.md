# Matriz de Rastreabilidade â€” MVP

| Requisito | Regra/critÃ©rio | CenÃ¡rio de teste | Tipo | AutomaÃ§Ã£o (Playwright) | EvidÃªncia | Status |
|---|---|---|---|---|---|---|
| RF-001 | Calcular CT-e 57 vÃ¡lido com data vigente | Calcular operaÃ§Ã£o com payload vÃ¡lido e receber tributaÃ§Ã£o calculada | @integration-real @smoke | `tests/api/calcular-tributacao.spec.ts` (planejado) | A coletar | Pendente |
| RF-001/RF-005 | Mapear VSN-015 data nÃ£o vigente | Enviar data 2026-12-17 para tpDoc 57 e receber erro rastreÃ¡vel | @negative @contract | `tests/api/calcular-tributacao-negativos.spec.ts` (planejado) | A coletar | Pendente |
| RF-001/RF-005 | Mapear VSN-022 cClassTrib incompatÃ­vel | Enviar cClassTrib incompatÃ­vel e receber erro mapeado | @negative | `tests/api/calcular-tributacao-negativos.spec.ts` (planejado) | A coletar | Pendente |
| RF-002 | Persistir operaÃ§Ã£o e resultado | Calcular com sucesso e validar registro no retorno/consulta | @integration-real | `tests/api/operacoes-persistencia.spec.ts` (planejado) | A coletar | Pendente |
| RF-003 | Consultar por ID | Buscar operaÃ§Ã£o existente apÃ³s cÃ¡lculo | @api @integration-real | `tests/api/consultar-operacao.spec.ts` (planejado) | A coletar | Pendente |
| RF-003 | ID inexistente | Buscar ID inexistente retorna 404 | @negative | `tests/playwright/tests/api/calcular-tributacao.spec.ts` | Execução Playwright local 2026-12-17 | Concluído |
| RF-004 | Health da API | GET /health retorna status esperado | @smoke @api | `tests/playwright/tests/api/health.spec.ts` | Execução Playwright local 2026-12-17 | Concluído |
| RNF-001 | ValidaÃ§Ã£o de entrada | Campos obrigatÃ³rios ausentes retornam 400 | @negative | `tests/api/validacao-entrada.spec.ts` (planejado) | A coletar | Pendente |
| RNF-002 | Timeout/indisponibilidade calculadora | Simular indisponibilidade e receber 503/504 mapeado | @resilience @negative | `tests/playwright/tests/api/resiliencia-calculadora.spec.ts` | Execução Playwright local 2026-12-18 (7 passed total) | Concluído |
| RNF-006 | Suite Playwright exclusiva/configurada | ExecuÃ§Ã£o local/CI com relatÃ³rio | @regression | `playwright.config.ts` + scripts npm | A coletar | Pendente |

