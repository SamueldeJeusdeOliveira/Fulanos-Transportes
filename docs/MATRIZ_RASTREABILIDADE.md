# Matriz de Rastreabilidade — MVP

| Requisito | Regra/critério | Cenário de teste | Tipo | Automação (Playwright) | Evidência | Status |
|---|---|---|---|---|---|---|
| RF-001 | Calcular CT-e 57 válido com data vigente | Calcular operação com payload válido e receber tributação calculada | @integration-real @smoke | `tests/api/calcular-tributacao.spec.ts` (planejado) | A coletar | Pendente |
| RF-001/RF-005 | Mapear VSN-015 data não vigente | Enviar data 2026-12-17 para tpDoc 57 e receber erro rastreável | @negative @contract | `tests/api/calcular-tributacao-negativos.spec.ts` (planejado) | A coletar | Pendente |
| RF-001/RF-005 | Mapear VSN-022 cClassTrib incompatível | Enviar cClassTrib incompatível e receber erro mapeado | @negative | `tests/api/calcular-tributacao-negativos.spec.ts` (planejado) | A coletar | Pendente |
| RF-002 | Persistir operação e resultado | Calcular com sucesso e validar registro no retorno/consulta | @integration-real | `tests/api/operacoes-persistencia.spec.ts` (planejado) | A coletar | Pendente |
| RF-003 | Consultar por ID | Buscar operação existente após cálculo | @api @integration-real | `tests/api/consultar-operacao.spec.ts` (planejado) | A coletar | Pendente |
| RF-003 | ID inexistente | Buscar ID inexistente retorna 404 | @negative | `tests/api/consultar-operacao.spec.ts` (planejado) | A coletar | Pendente |
| RF-004 | Health da API | GET /health retorna status esperado | @smoke @api | `tests/api/health.spec.ts` (planejado) | A coletar | Pendente |
| RNF-001 | Validação de entrada | Campos obrigatórios ausentes retornam 400 | @negative | `tests/api/validacao-entrada.spec.ts` (planejado) | A coletar | Pendente |
| RNF-002 | Timeout/indisponibilidade calculadora | Simular indisponibilidade e receber 503/502 mapeado | @resilience | `tests/api/resiliencia-calculadora.spec.ts` (planejado) | A coletar | Pendente |
| RNF-006 | Suite Playwright exclusiva/configurada | Execução local/CI com relatório | @regression | `playwright.config.ts` + scripts npm | A coletar | Pendente |