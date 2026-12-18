# ADR-0002 — Stack da aplicação: .NET + SQL Server + Docker

- Status: Aceito (planejamento)
- Data: 2026-12-17

## Decisão
- Implementar API própria em **ASP.NET Core (.NET)**.
- Persistência em **SQL Server** (container Docker existente no compose).
- Integração fiscal em container Docker separado (calculadora oficial).
- Orquestração local via `docker-compose`.

## Justificativa
- Adequação a API empresarial e ecossistema .NET.
- SQL Server alinhado ao requisito do usuário.
- Isolamento da calculadora oficial (serviço externo/local) por container.
- Testabilidade com Playwright via HTTP (independente da stack interna).

## Consequências
- Necessário SDK .NET para build local/CI.
- EF Core para persistência e migrations.
- Health checks e configuração por ambiente obrigatórios.