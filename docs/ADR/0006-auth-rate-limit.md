# ADR-0006 - Autenticação por API key e rate limit no MVP

- Status: Aceito
- Data: 2026-12-19

## Contexto
RNF-005 previa segurança básica e `docs/RISCOS.md` mantinha R-013 (ausência de auth/rate-limit) como pendente fora do MVP. A API expõe cálculo fiscal e consulta de operações e precisa de um controle mínimo sem introduzir usuários/sessões/JWT neste incremento.

## Decisão
- Proteger apenas os endpoints sob `/api` com **API key** enviada no header configurável (`Security:ApiKeyHeader`, padrão `X-Api-Key`).
- Configuração por ambiente via `Security__ApiKey`, `Security__ApiKeyHeader`, `Security__RateLimitPermitLimit` e `Security__RateLimitWindowSeconds`; a aplicação falha no startup se `Security:ApiKey` estiver ausente/vazia (Fail Fast).
- Comparar a chave em tempo constante (`CryptographicOperations.FixedTimeEquals`).
- Aplicar **rate limit** com partição por chave de API (quando presente; uso principal após autenticação) ou IP (fallback), política `api` via `RateLimitPartition.GetFixedWindowLimiter`.
- Respostas: `401` padronizado (`application/problem+json`) para ausência/chave inválida; `429` com `Retry-After` quando aplicável.
- Manter `/health` e `/health/ready` públicos: sondas e CI dependem desses endpoints e não devem exigir segredo.

## Consequências
- Clientes existentes precisam enviar a chave no header; suíte Playwright e CI foram atualizados.
- A chave é um segredo de implantação; nunca deve ser commitada. `.env.example` traz apenas placeholder; `appsettings*.json` e CI usam valores vazios/de teste, sobrescritos por variáveis de ambiente.
- Não há autorização por usuário/escopo, rotação automática, JWT ou auditoria avançada neste incremento (fora do escopo).
- O rate limit é em memória por instância; em múltiplas instâncias, cada uma mantém sua própria janela (limitação documentada).
