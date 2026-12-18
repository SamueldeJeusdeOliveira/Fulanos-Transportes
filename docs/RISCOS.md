# Registro de Riscos — MVP

| ID | Risco | Tipo | Prob. | Impacto | Mitigação | Status |
|---|---|---|---|---|---|---|
| R-001 | Base/versão da calculadora local desatualizada (1.0.2 vs 1.7.3-a286b4b3) | Técnico/Integração | Média | Alto | Registrar versão em health/evidências; pinagem de imagem/build; teste de contrato; documentar | Aberto (mitigado parcialmente por documentação) |
| R-002 | Vigência por data causar rejeição (VSN-015) | Negócio/Integração | Alta | Alto | Validar/mensagens claras; testes com data vigente e não vigente; parametrizar data em testes | Aberto |
| R-003 | Payload fiscal complexo gerar 400/422 | Técnico | Alta | Médio | DTOs, validação, builders de teste, contrato OpenAPI, mapeador isolado | Aberto |
| R-004 | cClassTrib/NCM incompatíveis para CT-e/transporte | Fiscal/Funcional | Média | Alto | Usar dados evidenciados em testes; exigir entrada explícita; documentar que não é recomendação fiscal | Aberto |
| R-005 | HTTP 200 com `INCONSISTENCIA_ENTRADA` ser tratado como sucesso | Lógico | Média | Alto | Mapear estado por item; regra explícita no caso de uso; testes negativos | Aberto |
| R-006 | Indisponibilidade/timeout da calculadora | Operacional | Média | Alto | Timeout, cancelamento, healthcheck, erro padronizado, teste de resiliência controlado | Aberto |
| R-007 | Vazamento de segredos/PII em logs ou repo | Segurança | Baixa | Alto | `.env` ignorado, logs sanitizados, sem payload sensível desnecessário, revisão | Aberto |
| R-008 | Acoplamento ao contrato externo | Arquitetura | Média | Médio | Gateway/adapter + DTOs internos + testes de contrato | Aberto |
| R-009 | Testes frágeis por dependência real | QA | Média | Médio | Separar integração real de testes simulados; dados controlados; tags; retries só CI | Aberto |
| R-010 | Falha ao interpretar “calculado” com tributo zero (ex.: exportação) | Negócio | Média | Médio | Expor estado/memória de cálculo; não inferir sucesso fiscal além do retorno; testes específicos | Aberto |