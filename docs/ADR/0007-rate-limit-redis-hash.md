# ADR-0007 - Rate limit distribuído em Redis e partição com hash

- Status: Aceito
- Data: 2026-12-23

## Contexto
O ADR-0006 adotou rate limit em memória por instância (`FixedWindowRateLimiter`), com a chave de API em claro como chave de partição. Em múltiplas réplicas, cada instância contava isoladamente (limite efetivo = limite × réplicas) e a chave bruta aparecia em estruturas internas. O relatório de 2026-12-19 (P2) registrou a evolução para store distribuído + hash da chave.

## Decisão
- Manter a política `api` do middleware de rate limiting (mesmas respostas `429`/`Retry-After`), trocando o estado para **Redis** quando `Redis:ConnectionString` (`Redis__ConnectionString`) estiver configurada.
- Sem connection string configurada, manter o fallback em memória do framework (compatibilidade local/CI parcial).
- Partição por **SHA-256** da chave/IP: a chave em claro nunca é usada como chave de partição nem como chave no Redis. Chave no Redis: `ratelimit:api:{sha256}:p{PermitLimit}w{WindowSeconds}` — incluir limite/janela evita disputa entre configurações distintas (ex.: teste isolado com limite baixo).
- Janela fixa distribuída com script Lua atômico (`INCRBY` + `PEXPIRE` + `PTTL`) via `StackExchange.Redis`; implementação em `src/FulanosTransportes.Api/RateLimiting/RedisFixedWindowRateLimiter.cs` sobre a API pública do `RateLimiter`.
- **Fail-open** em indisponibilidade do Redis: registra-se warning e a requisição é permitida; a API não derruba por causa do store de rate limit (conexão com `AbortOnConnectFail=false`).
- Serviço `redis` no `docker-compose.yml` (imagem pinada `redis:7.4-alpine`, AOF habilitado, healthcheck `redis-cli ping`); CI sobe e aguarda o Redis e define `Redis__ConnectionString`.

## Consequências
- Em produção com Redis, o limite passa a ser global por partição, independentemente do número de réplicas.
- Nova dependência operacional (Redis) e custo de 1 round-trip por requisição limitada.
- Testes isolados de rate limit (Playwright) herdam a connection string do ambiente; a separação por limite/janela na chave evita colisão com o contador principal.
- O fallback em memória continua útil fora do compose, mas seus contadores são por instância (limitação já documentada no ADR-0006).
