# Requisitos (MVP) — Fulanos Transportes Nacionais LTDA

## Contexto
API empresarial para simular operação de frete rodoviário de cargas (Simples Nacional) e calcular tributação CBS/IBS via integração real com a calculadora oficial da Receita Federal (Simples Nacional), com persistência e consulta.

## Premissas confirmadas
- Empresa fictícia: **Fulanos Transportes Nacionais LTDA**, regime **Simples Nacional**.
- Documento fiscal alvo do MVP: **CT-e (`tpDoc=57`)**.
- Atividade de transporte (evidência local): `cAtivSN=05` (transporte intermunicipal/interestadual de carga/passageiros), admissível para tpDoc 57.
- Endpoint fiscal padrão: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`.
- Base oficial local validada: `versaoApp=1.0.2`, `versaoDb=V0074` (perfil offline). Vigência de tpDocs para cálculo inicia em 2027-01-01 na base observada.

## Requisitos Funcionais (RF)

| ID | Requisito | Critério de aceite (resumo) | Prioridade |
|---|---|---|---|
| RF-001 | Calcular tributação de operação de frete (CT-e/57, Simples Nacional) via calculadora oficial real | Dado payload válido e data vigente, API chama calculadora real, retorna resultado normalizado (estado por item, CBS/IBS/total, metadados da calculadora) com status 200/201 conforme contrato; erros fiscais mapeados | Alta |
| RF-002 | Persistir operação de frete e resultado do cálculo | Após cálculo, operação recebe ID único e é salva no SQL Server com dados de entrada resumidos, resultado, status e timestamps; falha de persistência não gera falso sucesso | Alta |
| RF-003 | Consultar operação de frete por ID | `GET` por ID retorna operação persistida com status e resultado; ID inexistente retorna 404 padronizado | Alta |
| RF-004 | Expor saúde da aplicação e dependências | `GET /health` responde liveness da API (200 sem consultar dependências); `GET /health/ready` consulta SQL Server e calculadora oficial reais, responde 200 quando saudáveis e 503 quando degradados/indisponíveis, com status por dependência e versão da calculadora | Média |
| RF-005 | Mapear erros da calculadora para contrato da API | Erros VSN/HTTP/timeout/indisponibilidade retornam ProblemDetails/erro padronizado com código interno, mensagem, detalhe rastreável e status adequado | Alta |

## Requisitos Não Funcionais (RNF)

| ID | Requisito | Critério de aceite (resumo) |
|---|---|---|
| RNF-001 | Validação de entrada (Fail Fast) | Campos obrigatórios/formatos inválidos retornam 400 com detalhes por campo; não chamar calculadora quando entrada for inválida |
| RNF-002 | Integração real isolada por gateway | Comunicação com calculadora fica em adapter dedicado; domínio não depende de HTTP/DTO externo |
| RNF-003 | Resiliência mínima | Timeout configurável, CancellationToken, tratamento de 4xx/5xx/timeout/JSON inválido; sem retry cego |
| RNF-004 | Observabilidade segura | Logs estruturados com correlationId/tempo/status; sem segredos/PII indevida |
| RNF-005 | Segurança básica | Sem segredos no repo; erros sem stack trace; validação de entrada; CORS/config por ambiente |
| RNF-006 | Testabilidade/QA | Suite Playwright+TS exclusiva cobre smoke/api/contrato/integração real/negativos/regressão com evidências |
| RNF-007 | Documentação e rastreabilidade | Requisitos mapeados para testes e evidências; limitações documentadas |

## Fora de escopo (MVP)
- Autenticação/autorização completa (pode ser planejada).
- Cálculo para todos os tipos de documento fiscais.
- Interface gráfica (UI).
- Emissão real de CT-e/NFS-e.
- Regras fiscais oficiais além do que a calculadora oficial retornar.