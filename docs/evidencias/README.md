# Evidências de Qualidade e Execução

Índice central de evidências reais do projeto **Fulanos Transportes**. Nenhum resultado neste diretório é simulado.

## 1. Execuções de CI (GitHub Actions)
- **PR #16 (`b1d85c8`)** — Merge de `test/e2e-demo-ui` (29 testes Playwright: 25 API + 4 UI).
- **PR #15 (`582a4e0`)** — Merge de `--no-build` nas instâncias isoladas, `README.md` (Mermaid + ADRs), `STATUS_PROJETO.md` e `AVALIACAO_PORTFOLIO.md`.
- **PR #14 (`7220e0c`)** — Launcher `Testar-API.cmd` + verificação automática de requisitos (`build-and-test` PASS em 2m40s — [run 51691288202](https://github.com/SamueldeJeusdeOliveira/Fulanos-Transportes/actions/runs/51691288202/job/159790075614)).
- **PR #13 (`4a82e65`)** — Auditoria de autenticação persistida em banco (CI verde).

## 2. Validação Local da Máquina (2026-12-24)
- `docs/demo/verificar-requisitos.ps1` (com Docker Desktop ativo):
  - **Resultado:** `0 FAIL, 0 WARN` (exit code `0`).
  - Ambiente validado: Windows, PowerShell 5.1, Docker CLI/Compose, .NET SDK 11 (`11.0.100`/`11.0.101`), SQL Server, Redis, calculadora oficial e API saudáveis.

## 3. Como Gerar e Visualizar o Relatório HTML do Playwright
```powershell
cd tests/playwright
npx playwright test
npx playwright show-report
```
No CI, o artefato `playwright-report` fica disponível para download por 7 dias em cada execução do workflow `.github/workflows/ci.yml`.
