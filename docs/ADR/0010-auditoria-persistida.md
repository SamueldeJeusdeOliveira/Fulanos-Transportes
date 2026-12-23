# ADR-0010 - Auditoria de auth persistida em banco

- Status: Aceito
- Data: 2026-12-23

## Contexto
O ADR-0008 adotou auditoria por log estruturado e registrou a persistência em banco como evolução futura. Logs são voláteis e difíceis de consultar por cliente/motivo; a trilha de decisões de autenticação/autorização em `/api` precisa ser consultável.

## Decisão
- Nova entidade `RegistroAuditoriaAuth` (tabela `RegistrosAuditoriaAuth`, migration `AuditoriaAuthPersistida`): instante UTC, `ClientId` (vazio quando desconhecido), resultado (`Success`/`Denied`), motivo (`missing_header`, `invalid_key`, `scope_denied`, `authenticated`), escopo exigido, método, rota, IP de origem e status HTTP final. **Nunca** a chave ou parte dela.
- Gravação no middleware de auth, dentro do fluxo da requisição (uma escrita por decisão, via `IAuditoriaAuthRepository`):
  - negações: antes da resposta 401/403, com o status correspondente;
  - sucessos: após `next()`, com o status final real (em exceção downstream, registra `500` e relança).
- Falha de escrita é **fail-open** (log de erro, desfecho inalterado): a auditoria não deve derrubar a API nem alterar contratos.
- Leitura: `GET /api/v1/auditoria?take=N` (1–200, padrão 50; mais recentes primeiro), protegido pelo novo escopo `auditoria:consultar` (também incluído no conjunto total da chave legada).
- Logs estruturados do ADR-0008 são mantidos em paralelo (observabilidade imediata).

## Consequências
- Custo de 1 escrita por requisição autenticada em `/api`; queries futuras podem filtrar por `ClientId`/período usando os índices criados.
- Retenção/LGPD: IP e ClientId ficam sujeitos à política de retenção do ambiente (não tratada aqui).
- A suíte passa a cobrir a persistência ponta a ponta (negação `scope_denied` gravada e localizada via endpoint).
