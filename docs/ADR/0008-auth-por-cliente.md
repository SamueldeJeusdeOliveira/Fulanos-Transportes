# ADR-0008 - Autenticação por cliente: múltiplas chaves, escopos e rotação

- Status: Aceito
- Data: 2026-12-23

## Contexto
O ADR-0006 adotou uma única API key estática por ambiente. O relatório de 2026-12-19 (P2) registrou a evolução necessária antes de exposição real: chaves por cliente, rotação, escopos e auditoria.

## Decisão
- Além da chave legada `Security:ApiKey` (compatibilidade, cliente `legacy` com todos os escopos), aceitar múltiplas credenciais em `Security:ApiKeys[]`, cada uma com `Id` (cliente), `Key`, `Scopes`, `Active` e `ExpiresAt` opcional. Exemplo via ambiente: `Security__ApiKeys__0__Id`, `__Key`, `__Scopes__0`, `__Active`, `__ExpiresAt`.
- Escopos conhecidos e validados no startup (fail-fast para valor inválido):
  - `frete:calcular` — `POST /api/v1/operacoes-frete/calcular-tributacao`
  - `frete:consultar` — `GET /api/v1/operacoes-frete/{id}`
- Comparação por **hash SHA-256** em tempo constante (`FixedTimeEquals` sobre os digests), iterando todas as credenciais; entradas inativas ou expiradas nunca autenticam.
- Respostas: `401` (ausente/inválida/inativa/expirada, com `WWW-Authenticate` do ADR do incremento 2) e `403 problem+json` quando autenticado e sem o escopo exigido.
- **Rotação** operacional: adicionar nova entrada ativa para o mesmo `Id`, publicar, depois inativar/expirar a antiga (sem downtime e sem reescrever segredos no código).
- **Auditoria por log estruturado** no middleware: sucesso (`AuthSuccess ClientId=...`), negações (`AuthDenied Reason=missing_header|invalid_key|scope_denied ...`) — nunca com a chave (nem parte dela).
- Startup falha (fail-fast) se não houver nenhuma credencial ativa/não expirada — preserva o comportamento do ADR-0006.

## Consequências
- Clientes podem ter permissões mínimas (ex.: somente consultar), reduzindo o raio de uma chave vazada.
- A chave legada continua funcionando até migração completa; removê-la é um passo operacional futuro (basta esvaziar `Security__ApiKey` quando todos usarem chaves próprias).
- Auditoria persistida em banco (tabela consultável) fica como evolução futura; por ora a trilha é o log da aplicação (stdout/agregador).
- Configuração cresce (índices de ambiente); `.env.example` traz exemplo comentado e o ADR documenta o formato.
