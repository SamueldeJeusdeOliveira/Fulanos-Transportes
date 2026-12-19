# Registro de Riscos â€” MVP

| ID | Risco | Tipo | Prob. | Impacto | MitigaÃ§Ã£o | Status |
|---|---|---|---|---|---|---|
| R-001 | Base/versão da calculadora local desatualizada ou drift de build (1.0.2/V0074 vs 1.7.3-a286b4b3 observado anteriormente) | Técnico/Integração | Média | Alto | Refs pinadas por padrão (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2`) no Dockerfile/compose/.env.example; bump controlado com rebuild + Playwright + CI + atualização de docs/evidências | Mitigado por pinagem (risco residual: app remoto reportado mais novo sem tag equivalente no repo da API) |
| R-002 | VigÃªncia por data causar rejeiÃ§Ã£o (VSN-015) | NegÃ³cio/IntegraÃ§Ã£o | Alta | Alto | Data explÃ­cita no contrato; mensagens claras; testes com data vigente e nÃ£o vigente | Mitigado (testado; regra dependente da base oficial) |
| R-003 | Payload fiscal complexo gerar 400/422 | TÃ©cnico | Alta | MÃ©dio | DTOs, validaÃ§Ã£o fail-fast no caso de uso, contrato OpenAPI, mensagens rastreÃ¡veis | Mitigado |
| R-004 | cClassTrib/NCM incompatÃ­veis para CT-e/transporte | Fiscal/Funcional | MÃ©dia | Alto | Usar apenas dados evidenciados em testes; exigir entrada explÃ­cita; documentar que nÃ£o Ã© recomendaÃ§Ã£o fiscal | Aberto (controlado por massa de teste) |
| R-005 | HTTP 200 com `INCONSISTENCIA_ENTRADA` ser tratado como sucesso | LÃ³gico | MÃ©dia | Alto | Mapear erros por item (`objetos[].erros`); regra explÃ­cita no caso de uso; testes negativos | Mitigado |
| R-006 | Indisponibilidade/timeout da calculadora | Operacional | MÃ©dia | Alto | Timeout configurÃ¡vel, `CancellationToken`, erro padronizado (502/503/504), teste de resiliÃªncia controlado | Mitigado |
| R-007 | Vazamento de segredos/PII em logs ou repo | SeguranÃ§a | Baixa | Alto | `.env` ignorado; senha removida do `appsettings`; config por ambiente; payload sensÃ­vel reduzido | Mitigado no cÃ³digo (ressalva: histÃ³rico git antigo contÃ©m senha de exemplo; nÃ£o reescrito sem autorizaÃ§Ã£o) |
| R-008 | Acoplamento ao contrato externo | Arquitetura | MÃ©dia | MÃ©dio | Gateway/adapter + DTOs internos + mapeamento centralizado | Mitigado |
| R-009 | Testes frÃ¡geis por dependÃªncia real | QA | MÃ©dia | MÃ©dio | IntegraÃ§Ã£o real separada de simulaÃ§Ã£o controlada; dados versionados; tags; retries apenas no CI | Mitigado |
| R-010 | Falha ao interpretar â€œcalculadoâ€ com tributo zero (ex.: exportaÃ§Ã£o) | NegÃ³cio | MÃ©dia | MÃ©dio | Expor estado/memÃ³ria de cÃ¡lculo; nÃ£o inferir sucesso fiscal alÃ©m do retorno | Aberto (sem cenÃ¡rio de exportaÃ§Ã£o no MVP) |
| R-011 | DivergÃªncia de schema entre ambientes sem versionamento | TÃ©cnico/Operacional | MÃ©dia | Alto | Migration EF Core inicial; `MigrateAsync` no startup; baseline para bancos legados via `EnsureCreated`; criaÃ§Ã£o do DB em volume limpo antes de consultar pendÃªncias | Mitigado (falha 4060 em CI identificada e corrigida) |
| R-012 | `/health` nÃ£o verifica dependÃªncias (SQL Server/calculadora) | Operacional | MÃ©dia | MÃ©dio | `/health` mantido como liveness; `/health/ready` com checks reais de SQL Server e calculadora (versÃ£o via gateway), 503 quando degradado/indisponÃ­vel; cenÃ¡rio degradado testado sem mock | Mitigado (RF-004 concluÃ­do) |



| R-013 | Exposição sem autenticação/rate limit | Segurança | Média | Alto | API key obrigatória em /api (header configurável, comparação em tempo constante, fail-fast no startup) + rate limit fixo por chave/IP; health público; testes Playwright de 401/429; segredos apenas por ambiente | Mitigado no MVP (sem usuário/escopo/JWT; limite em memória por instância) |

