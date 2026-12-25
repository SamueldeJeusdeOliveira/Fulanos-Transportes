# Avaliação Técnica de Portfólio — Fulanos Transportes (QA Automation / Quality Engineering)

> Avaliação honesta sob a ótica de um Tech Lead / entrevistador técnico para vagas de **QA Automation Júnior**, **Analista de Testes de Software** e **SDET em nível inicial**. Baseada apenas em código, documentação e evidências reais do repositório.

---

## 1. Competências Demonstradas (com evidência real)

| Competência | Evidência concreta no repositório |
| :--- | :--- |
| **Automação de API com Playwright + TypeScript** | 25 cenários em 8 arquivos `.spec.ts` usando `APIRequestContext`, tags (`@smoke`, `@integration-real`, `@negative`, `@security`, `@resilience`, `@monitor`). |
| **Testes de integração reais (sem mocks artificiais)** | Integração real com SQL Server 2022, Redis e a calculadora oficial da Receita Federal (`calculadora-rtc-simples-nacional`). |
| **Testes negativos e mapeamento de regras de negócio** | Validação `400` de payload inválido, `404` para operação inexistente, `VSN-015` (data não vigente) e `VSN-022` (`cClassTrib` incompatível). |
| **Testes de segurança de API** | Autenticação por API Key (tempo constante), múltiplas chaves por cliente com escopos (`401`/`403`), rotação/expiração, rate limit em Redis (`429` + `Retry-After`) e auditoria persistida em banco sem vazar segredos. |
| **Resiliência e observabilidade** | Separação entre liveness (`/health`) e readiness (`/health/ready`), teste de indisponibilidade controlada da calculadora e monitoramento da versão pinada vs. remota. |
| **Docker e ambientes reproduzíveis** | `docker-compose.yml` com SQL Server, Redis e calculadora oficial pinada (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2`), além de `Testar-API.cmd` com verificação automática de requisitos. |
| **CI/CD com GitHub Actions** | Pipeline `.github/workflows/ci.yml` que restaura/compila .NET 11, sobe containers, executa Playwright e publica `playwright-report` como artefato. |
| **Engenharia de documentação e governança** | 10 ADRs documentados, matriz de rastreabilidade, plano de testes, riscos, limitações técnicas transparentes e relatórios de mudança com timestamp real. |

## 2. Competências Ainda Não Demonstradas

- **Testes E2E de interface web (browser):** a aplicação é uma API REST + testador HTML simples (`/demo`); ainda não há testes de UI com locators/Page Objects no Playwright.
- **Testes unitários isolados em C#:** por decisão arquitetural (`ADR-0003`), o projeto usa exclusivamente Playwright + TypeScript.
- **Testes de carga/performance (k6, JMeter, etc.):** não há métricas de throughput ou latência sob carga.
- **Política de retenção/LGPD da auditoria persistida:** registrada como pendência futura no `ADR-0010`.

## 3. Pontos Fortes e Fragilidades

**Pontos fortes:**
- Rigor técnico raro em projetos de portfólio júnior (ADRs, pinagem de dependência externa, auditoria sem vazamento de segredos, CI verde).
- Transparência sobre limitações e riscos (nunca inventa regra fiscal nem declara teste aprovado sem executar).
- Facilidade de demonstração via `Testar-API.cmd` + `/demo`.

**Fragilidades observadas na auditoria (2026-12-24):**
- Testes que sobem uma segunda instância da API (`auth-clientes.spec.ts` e `@resilience`) falham por lock de DLL/porta se já houver uma instância `FulanosTransportes.Api` em execução em `bin/Release`.
- Pasta `docs/evidencias/` estava vazia no repositório (evidências ficam nos relatórios de CI e no Obsidian).
- `docs/STATUS_PROJETO.md` precisava de sincronização com a branch e a contagem real de 25 testes.

## 4. Perguntas Técnicas Prováveis em Entrevistas

1. **Por que separar `/health` (liveness) de `/health/ready` (readiness)?** *(Ref: ADR-0004)*
2. **Como você garante que a suíte de testes não quebre quando a calculadora oficial da Receita atualizar?** *(Ref: ADR-0005 e ADR-0009)*
3. **Qual a diferença entre `401 Unauthorized` e `403 Forbidden` na sua implementação de auth por cliente?** *(Ref: ADR-0008)*
4. **Por que usar Redis com partição por hash para rate limit em vez de memória local?** *(Ref: ADR-0007)*
5. **Como evitar vazamento de API keys em logs e na auditoria persistida?** *(Ref: ADR-0008 e ADR-0010)*
6. **Por que o teste `auth-clientes.spec.ts` falhou na execução local enquanto a API já estava rodando?** *(Conflito de instância/lock em `bin/Release` — boa história real de diagnóstico!)*

## 5. Melhorias Prioritárias (por impacto)

1. **Alta:** permitir que `auth-clientes.spec.ts` e `@resilience` usem `--output` / diretório temporário ou porta/build isolados para não conflitar com uma API já rodando localmente.
2. **Média:** adicionar testes Playwright de UI no `/demo` (usando locators orientados ao usuário e `aria-live`) para demonstrar também automação E2E de browser.
3. **Média:** definir política de retenção/LGPD da tabela de auditoria de auth (`ADR-0010`).
4. **Baixa:** adicionar badge/link público para um run recente do CI e captura real do relatório HTML do Playwright em `docs/evidencias/`.
