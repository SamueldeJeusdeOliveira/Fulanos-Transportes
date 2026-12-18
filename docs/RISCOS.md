# Registro de Riscos — MVP

| ID | Risco | Tipo | Prob. | Impacto | Mitigação | Status |
|---|---|---|---|---|---|---|
| R-001 | Base/versão da calculadora local desatualizada (1.0.2/V0074 vs 1.7.3-a286b4b3) | Técnico/Integração | Média | Alto | Registrar versão em evidências; gateway isolado; documentar limitações; permitir atualização controlada da imagem/build | Aberto (mitigado parcialmente por documentação) |
| R-002 | Vigência por data causar rejeição (VSN-015) | Negócio/Integração | Alta | Alto | Data explícita no contrato; mensagens claras; testes com data vigente e não vigente | Mitigado (testado; regra dependente da base oficial) |
| R-003 | Payload fiscal complexo gerar 400/422 | Técnico | Alta | Médio | DTOs, validação fail-fast no caso de uso, contrato OpenAPI, mensagens rastreáveis | Mitigado |
| R-004 | cClassTrib/NCM incompatíveis para CT-e/transporte | Fiscal/Funcional | Média | Alto | Usar apenas dados evidenciados em testes; exigir entrada explícita; documentar que não é recomendação fiscal | Aberto (controlado por massa de teste) |
| R-005 | HTTP 200 com `INCONSISTENCIA_ENTRADA` ser tratado como sucesso | Lógico | Média | Alto | Mapear erros por item (`objetos[].erros`); regra explícita no caso de uso; testes negativos | Mitigado |
| R-006 | Indisponibilidade/timeout da calculadora | Operacional | Média | Alto | Timeout configurável, `CancellationToken`, erro padronizado (502/503/504), teste de resiliência controlado | Mitigado |
| R-007 | Vazamento de segredos/PII em logs ou repo | Segurança | Baixa | Alto | `.env` ignorado; senha removida do `appsettings`; config por ambiente; payload sensível reduzido | Mitigado no código (ressalva: histórico git antigo contém senha de exemplo; não reescrito sem autorização) |
| R-008 | Acoplamento ao contrato externo | Arquitetura | Média | Médio | Gateway/adapter + DTOs internos + mapeamento centralizado | Mitigado |
| R-009 | Testes frágeis por dependência real | QA | Média | Médio | Integração real separada de simulação controlada; dados versionados; tags; retries apenas no CI | Mitigado |
| R-010 | Falha ao interpretar “calculado” com tributo zero (ex.: exportação) | Negócio | Média | Médio | Expor estado/memória de cálculo; não inferir sucesso fiscal além do retorno | Aberto (sem cenário de exportação no MVP) |
| R-011 | Divergência de schema entre ambientes sem versionamento | Técnico/Operacional | Média | Alto | Migration EF Core inicial; `MigrateAsync` no startup; baseline para bancos legados via `EnsureCreated`; criação do DB em volume limpo antes de consultar pendências | Mitigado (falha 4060 em CI identificada e corrigida) |
| R-012 | `/health` não verifica dependências (SQL Server/calculadora) | Operacional | Média | Médio | `/health` mantido como liveness; `/health/ready` com checks reais de SQL Server e calculadora (versão via gateway), 503 quando degradado/indisponível; cenário degradado testado sem mock | Mitigado (RF-004 concluído) |
