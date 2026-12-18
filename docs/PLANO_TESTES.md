# Plano de Testes — MVP (Playwright + TypeScript)

## 1. Objetivo
Validar o MVP da API Fulanos Transportes (cálculo de tributação de frete CT-e/Simples Nacional, persistência e consulta) com evidências rastreáveis, usando **Playwright + TypeScript** como framework exclusivo de automação.

## 2. Escopo
### Em escopo
- API própria (ASP.NET Core) — endpoints de cálculo/consulta, liveness (`/health`) e readiness de dependências (`/health/ready`).
- Integração real local com calculadora oficial Simples Nacional (`nao-assistido`) em Docker.
- Persistência real em SQL Server Docker.
- Contratos, cenários negativos, mapeamento de erros VSN, resiliência controlada.

### Fora de escopo (MVP)
- UI/E2E browser (não existe UI).
- Testes de carga em ferramenta dedicada (apenas smoke de concorrência/tempo controlado via Playwright, se aplicável).

## 3. Estratégia (pirâmide pragmática)
- **Contrato/integração real (principal):** Playwright `APIRequestContext` contra API própria e ambiente Docker real.
- **Negativos/resiliência:** cenários controlados; mocks/simuladores apenas para indisponibilidade/timeout (marcados), sem substituir integração real.
- **Regressão:** suíte de cenários críticos versionados.
- **Complementar (não concorrente):** análise estática/SAST/dependências pode ser adicionada no CI, sem virar framework de teste funcional.

## 4. Tipos de teste
- `@smoke`: liveness, readiness de dependências reais e cálculo mínimo real.
- `@api`: comportamento HTTP/JSON da API própria.
- `@contract`: schema/estrutura de request/response/erros.
- `@integration-real`: fluxo real API própria + SQL Server + calculadora oficial.
- `@negative`: validações, VSN-015, VSN-022, campos ausentes, formatos inválidos.
- `@regression`: cenários críticos estáveis.
- `@resilience`: timeout/indisponibilidade da calculadora (simulado controlado).

## 5. Ambiente
- Docker Compose local: `sqlserver` + `calculadora-fiscal`.
- API própria em execução local (porta configurável, ex.: 5080).
- `.env` local (não versionar) baseado em `.env.example`.

## 6. Dados de teste (evidência base)
- Data vigente: `2027-01-01` (base local V0074).
- Cenário técnico válido observado:
  - `tpDoc=57`, `CRT=1`, `cAtivSN=05`, `cClassTrib=000001`, `ncm=01012100`, `baseCalculo=1000.00`, `valorImpostoSeletivo=0.00`
  - `aliquotasEfetivas` por anexo conforme schema real.
- Cenários negativos observados: VSN-015 (data não vigente), VSN-022 (cClassTrib incompatível), VSN-049 (NCM desconhecido).

## 7. Critérios de entrada
- Docker e dependências locais disponíveis.
- Contrato da API definido.
- Ambiente `.env` configurado.

## 8. Critérios de saída (MVP)
- 100% dos RFs do MVP com teste associado e executado.
- Sem defeitos críticos abertos.
- Evidências Playwright (HTML/trace/log) geradas.
- Limitações conhecidas documentadas.

## 9. Riscos de teste
- Instabilidade por dependência externa local/container.
- Dados fiscais mudarem com vigência/versão da base.
- Flakiness por ambiente. Mitigação: dados controlados, waits web-first/sem timeout fixo, isolamento, retries só em CI.