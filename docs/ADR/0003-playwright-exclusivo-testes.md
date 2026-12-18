# ADR-0003 — Automação de testes exclusiva com Playwright + TypeScript

- Status: Aceito
- Data: 2026-12-17

## Decisão
Toda a automação de testes do projeto será implementada com **Playwright + TypeScript** (`@playwright/test`, `APIRequestContext`).

## Escopo coberto por Playwright
- Smoke, API, contrato, integração real, negativos, regressão, resiliência, segurança automatizável.

## Regras
- Sem `waitForTimeout`.
- Sem dependência entre testes.
- AAA explícito.
- Tags para execução seletiva.
- Evidências: HTML report, traces/logs em falha.

## Consequências
- Não usar xUnit/NUnit/MSTest/Cypress/Selenium como suite concorrente.
- Validação de regras internas por comportamento observável da API/integração; arquitetura deve manter testabilidade.