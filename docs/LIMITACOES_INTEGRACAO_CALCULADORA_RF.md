# Limitações da Calculadora Oficial (Receita Federal/SERPRO) e Melhorias Necessárias na Nossa API

> Documento técnico de referência para o projeto **Fulanos Transportes Nacionais LTDA**.  
> Baseado em investigação real local (Docker) realizada em **2026-12-17**.  
> Este documento **não** declara conformidade fiscal/legal; registra apenas comportamento observado, limitações identificadas e controles que a nossa API deve implementar.

## 1. Escopo da evidência

Ambiente validado localmente (com autorização do responsável):
- Repositório do projeto: `D:\Projetos\Fulanos Tranportes\Fulanos-Transportes`
- Containers em execução (healthy): `fulanos-sqlserver` (1433) e `fulanos-calculadora-fiscal` (8082/9103)
- Calculadora oficial: `calculadora-rtc-simples-nacional` (perfil `offline`), imagem construída pelo `docker/calculadora-fiscal/Dockerfile` do projeto
- Fontes oficiais (MIT): 
  - https://github.com/ReceitaFederal/calculadora-rtc-simples-nacional
  - https://github.com/ReceitaFederal/calculadora-rtc-regime-regular

Evidências coletadas (HTTP local real):
- `GET http://localhost:9103/health` → 200 (UP)
- `GET http://localhost:8082/api/versao` → 200
- `GET http://localhost:8082/api/versao/status` → 200
- `GET http://localhost:8082/api/api-docs` → 200 (OpenAPI)
- `GET http://localhost:8082/api/calculadora/simples-nacional/atividades?...` → 200
- `POST http://localhost:8082/api/calculadora/observabilidade/simples-nacional/nao-assistido` → 422/200 conforme payload/data (testes controlados)

## 2. Limitações/comportamentos observados na calculadora oficial

| ID | Limitação observada (evidência) | Impacto no uso | O que nossa API precisa fazer |
|---|---|---|---|
| L-001 | **Versão local pode divergir do status remoto / tags disponíveis**: evidência anterior retornou `versaoApp=1.0.2`, `versaoDb=V0074` e `/api/versao/status` apontou remota `1.7.3-a286b4b3` sem tag equivalente no repo da API Simples Nacional no momento. | Pode haver divergência de contrato, regras, correções e códigos de erro entre base local e artefato remoto. | Refs pinadas por padrão (`REGIME_REGULAR_REF=1.7.3`, `SIMPLES_NACIONAL_REF=1.0.2`) no Dockerfile/compose/.env.example; expor versão em `/health/ready`; registrar evidência da versão em testes/docs; atualizar refs apenas com rebuild + validação Playwright/CI. |
| L-002 | **Habilitação de tpDoc é parametrizada por vigência no banco** (`VSN-015`). Consulta SQLite (somente leitura) na base local mostrou `TIPO_DFE_CALCULO_SIMPLES_NACIONAL` com início de vigência `2027-01-01` para tpDocs 2/3/4/5/6/8/10/12 (NF-e, NFC-e, CT-e, CT-e OS, BP-e, BP-e TM, NFS-e, NFCom). | Chamadas com `data` anterior à vigência retornam 422 `VSN-015` para tpDocs válidos no schema. | Validar `data` antes/depois com mensagem clara de negócio; mapear VSN-015 para erro compreensível; ter testes negativos com data não vigente; documentar regra de vigência; não “mascarar” com dados fictícios. |
| L-003 | **`/atividades` pode retornar lista vazia quando não há dados vigentes/compatíveis**. Com `data=2026-12-17` e `data=2026-01-01` sem contexto vigente retornou `[]`; com `data=2027-01-01` retornou atividades. | Cliente pode interpretar vazio como falha do sistema. | Tratar lista vazia como resposta válida; diferenciar “sem dados vigentes” de erro técnico; registrar contexto da consulta (data/tpDoc) em logs/evidências. |
| L-004 | **Contrato OpenAPI disponível, mas caminho real do docs é `/api/api-docs`** (não `/api/v3/api-docs`, que retornou 404). Swagger UI em `/api/swagger-ui.html`. | Testes/integrações podem falhar por caminho incorreto. | Configurar cliente/testes com caminho correto; validar contrato no CI/smoke; documentar endpoint real. |
| L-005 | **Endpoint antigo é marcado como obsoleto** (`POST /calculadora/observabilidade/simples-nacional` = deprecated). Existe endpoint recomendado `.../nao-assistido`. | Uso do endpoint obsoleto aumenta risco de incompatibilidade futura. | Padronizar integração no endpoint `nao-assistido` (após validação); encapsular em gateway para troca futura; registrar ADR. |
| L-006 | **Payload de entrada é complexo e sensível a regras de negócio/fiscais** (ex.: `aliquotasEfetivas` por anexo, `fatorR`, `impedimentoSublimite`, `semRedistribuicaoISS`, campos condicionais por tpDoc CRT/NFS-e). | Alto risco de erro 400/422 por montagem incorreta. | Criar DTOs próprios + mapeador explícito; validação de entrada na borda (Fail Fast); builders de request no teste; mensagens de erro rastreáveis; não expor contrato interno externo sem adaptação. |
| L-007 | **Códigos de erro de negócio/fiscal específicos (`VSN-*`) com estrutura ProblemDetail** (ex.: VSN-015, VSN-004, VSN-006, VSN-049). | Sem mapeamento, o consumidor recebe erro técnico difícil de tratar. | Mapear códigos VSN para erros de domínio/aplicação da nossa API (com código interno, mensagem, detalhe, pointer/campo); preservar rastreabilidade do erro original em log seguro; testes de contrato para erros. |
| L-008 | **Validação depende de catálogos/dados vigentes** (atividade, cClassTrib, NCM, NBS, tpDoc, data). Ex.: NCM `00000000` gerou `VSN-049` em teste. | Dados inválidos/defasados quebram cálculo. | Validar campos com regras de formato e presença; consultar catálogos oficiais quando aplicável; oferecer catálogo/apoio de consulta; testes com dados válidos reais (evidenciados). |
| L-009 | **Comportamento por data de fato gerador é crítico** (`data` rege vigências). | Cálculo “correto” depende da data informada; usar data errada muda resultado/validade. | Exigir data explícita no contrato; validar formato/timezone/regra de negócio; documentar semântica; testes de borda de vigência. |
| L-010 | **Respostas de sucesso podem conter estado por item não calculado/inconsistente** (modelo de observabilidade). Ex.: 200 com `estadoItem=INCONSISTENCIA_ENTRADA` e `erros[]`. | Cliente pode assumir sucesso total apenas por HTTP 200. | Tratar 200 como “processado”, não como “aprovado”; verificar estado por item/erros; converter para resultado de negócio claro (sucesso parcial/falha de validação) conforme contrato da nossa API. |
| L-011 | **Dependência externa/local em container Java + SQLite** (startup observado ~21s nos logs; healthcheck depende de actuator/porta 9103). | Indisponibilidade/latência no startup impactam API. | Health checks separados (liveness/readiness/dependência fiscal); timeout configurável; retry só para falhas transitórias seguras (com limite); circuit breaker se justificado; mensagens de indisponibilidade claras. |
| L-012 | **Sem autenticação observada no endpoint local offline** (ambiente de teste local). | Não assumir segurança por padrão em outros ambientes. | Não expor calculadora diretamente; nossa API deve ter controles próprios (authz/authn quando aplicável), rate limit/validação de entrada e logs sem dados sensíveis. |
| L-013 | **Swagger/actuator expostos por padrão no container local** (aviso nos logs: swagger/api-docs habilitados por padrão). | Exposição desnecessária em ambientes não locais. | Em produção, desabilitar/ restringir docs/actuator conforme política; manter apenas o necessário; documentar configuração segura. |
| L-014 | **Diferença semântica entre “serviço de transporte” (negócio) e contrato fiscal da calculadora**. CT-e (57) é suportado quando vigente e atividade 05 é compatível (evidência), mas o payload exige campos fiscais específicos (cClassTrib, NCM/NBS conforme regra, alíquotas efetivas por anexo etc.). | Risco de modelar API de negócio acoplada ao contrato fiscal. | Criar camada de domínio/DTO de negócio (frete) separada do DTO fiscal; mapear explicitamente; documentar regras simuladas vs dados fiscais reais. |
| L-015 | **Cálculo válido depende de combinação coerente de dados**. Ex.: CT-e 57 + atividade 05 + cClassTrib 000001 + NCM 01012100 + alíquotas anexo III retornou 200 calculado (evidência); combinações incorretas retornam erros/nao calculado. | Massa de teste frágil se não for baseada em evidência. | Criar massa de teste versionada e rastreável; capturar evidências reais; usar builders; separar smoke/contrato/regressão. |

## 3. Melhorias obrigatórias na nossa API (para evitar falhas no uso)

### 3.1 Contrato e validação
- Validar campos obrigatórios de negócio antes de chamar a calculadora (Fail Fast).
- Validar formato de `data`, valores monetários/decimais, enums internos, e IDs.
- Rejeitar payloads incompatíveis com o cenário suportado (MVP: Simples Nacional + CT-e 57, conforme decisão) com erro claro.
- Versionar contrato da nossa API (`/api/v1` ou equivalente) e documentar no Swagger.

### 3.2 Mapeamento e isolamento da integração fiscal
- Implementar `ICalculadoraFiscalGateway` (porta) e `ReceitaSimplesNacionalGateway` (adapter).
- Não deixar DTO da Receita vazar para domínio/controladores.
- Centralizar mapeamento de request/response/erros em um único componente testável.
- Registrar ADR do endpoint escolhido (`nao-assistido`) e da estratégia de vigência/data.

### 3.3 Resiliência e disponibilidade
- Timeout explícito por chamada (configurável por env).
- CancellationToken em toda cadeia HTTP.
- Tratamento de falhas: DNS/conexão recusada, timeout, 5xx, 4xx, JSON inválido, contrato inesperado.
- Retry apenas para falhas transitórias idempotentes (com backoff e limite) — justificar em ADR.
- Circuit breaker opcional (Polly) se houver evidência de instabilidade; não habilitar sem critério.

### 3.4 Observabilidade e diagnóstico
- Logs estruturados com `correlationId`, endpoint fiscal, status, tempo, código VSN, e identificador da operação (sem PII/segredos).
- Health checks: API própria, SQL Server, calculadora fiscal.
- Guardar evidências de integração real (relatórios Playwright, traces, logs de teste).

### 3.5 Persistência e consistência
- Persistir operação de frete, request fiscal resumido (sanitizado), resposta essencial, status, erros e timestamps.
- Garantir rastreabilidade por ID da operação.
- Não persistir segredos ou payloads com dados desnecessários.
- Definir transação/consistência para “calcular + salvar resultado”.

### 3.6 Segurança
- Não expor segredos no repositório (`.env` fora do Git; apenas `.env.example`).
- Validar entrada para evitar payloads malformados/injeção de log.
- Retornar erros sem stack trace interna ao cliente.
- Restringir Swagger/actuator em ambientes não-dev quando aplicável.

### 3.7 Testes (Playwright + TypeScript, exclusivo)
- Smoke: API própria no ar + dependências (health).
- Contrato: validar schema de resposta/erro da nossa API e contrato esperado da calculadora.
- Integração real: fluxo completo “calcular tributação de frete” usando calculadora local real (data vigente, CT-e 57, atividade 05) + SQL Server real.
- Negativos: campos ausentes, data inválida, data não vigente (VSN-015), tpDoc não suportado pelo nosso MVP, valores inválidos, NCM/cClassTrib inválidos.
- Regressão: cenários críticos com massa fixa versionada.
- Resiliência: timeout/indisponibilidade da calculadora (simulada de forma controlada e rotulada), sem substituir integração real.

## 4. Decisões preliminares sugeridas (aguardando aprovação no planejamento final)

- **Documento alvo MVP:** CT-e (`tpDoc=57`) para frete intermunicipal/interestadual de carga (atividade `05`).
- **Data de teste padrão (vigente):** `2027-01-01` (ou data vigente configurável), devido à vigência observada na base local.
- **Endpoint fiscal:** `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- **Cenário de sucesso técnico comprovado localmente:** tpDoc 57, CRT 1, cAtivSN 05, cClassTrib 000001, NCM 01012100, base 1000.00, IS 0.00, alíquotas anexo III informadas → cálculo retornado (CBS/IBS calculados).

## 5. Pendências de investigação (próximo passo)

- Confirmar conjunto mínimo de `cClassTrib`/NCM/NBS válido para cenário de transporte (CT-e) com evidência.
- Definir payload de negócio da nossa API (campos do frete) e mapeamento para o payload fiscal.
- Definir como usuário fornecerá alíquotas efetivas (entrada explícita no MVP ou perfil configurado) — sem inventar alíquota oficial.
- Validar comportamento de `nao-assistido` para CT-e com dados mais próximos do cenário real de frete.
- Registrar ADRs e matriz de rastreabilidade antes da implementação.

