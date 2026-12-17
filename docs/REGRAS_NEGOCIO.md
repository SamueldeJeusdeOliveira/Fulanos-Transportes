# Regras de Negócio — MVP

## Legenda
- **RB-SIM**: regra simulada do domínio da transportadora (não é regra fiscal oficial).
- **RB-INT**: regra de integração/contrato observada na calculadora oficial (evidência local).
- **RB-VAL**: regra de validação da nossa API.

## Regras

| ID | Tipo | Regra | Evidência/Origem | Impacto no teste |
|---|---|---|---|---|
| RB-SIM-001 | Simulada | A operação de frete deve possuir identificação, data, valor/base de cálculo, origem/destino e dados mínimos do tomador/serviço para registro interno. | Definição do MVP | Positivo/negativo de validação |
| RB-SIM-002 | Simulada | O MVP calcula tributação para operação de transporte no regime **Simples Nacional** usando CT-e (`tpDoc=57`) e atividade padrão `05` quando aplicável. | Decisão do projeto + evidência de atividade 05 admitir tpDoc 57 | Contrato/integração real |
| RB-SIM-003 | Simulada | Alíquotas efetivas (pIBSSN/pCBSSN por anexo) são informadas explicitamente no MVP; a API não inventa alíquotas oficiais. | Limitação/segurança de domínio | Validação/contrato |
| RB-INT-001 | Integração | Endpoint fiscal padrão: `POST /api/calculadora/observabilidade/simples-nacional/nao-assistido`. | OpenAPI local `/api/api-docs` | Smoke/integração |
| RB-INT-002 | Integração | A data da operação rege vigências. Na base local observada, tpDocs suportados para cálculo iniciam vigência em 2027-01-01; data não vigente pode retornar 422 `VSN-015`. | Teste real + consulta SQLite (somente leitura) | Negativo/regressão |
| RB-INT-003 | Integração | Para CT-e (`57`, CRT) o payload exige estrutura compatível (ex.: CRT, itens, baseCalculo, valorImpostoSeletivo, alíquotas efetivas). | OpenAPI + testes reais | Contrato/negativo |
| RB-INT-004 | Integração | Resposta HTTP 200 da calculadora pode conter `estadoItem=INCONSISTENCIA_ENTRADA` com erros; 200 não significa “cálculo fiscal aprovado”. | Teste real (VSN-004/006/049/022) | Mapeamento/contrato |
| RB-INT-005 | Integração | Combinação válida observada: tpDoc 57, data 2027-01-01, cAtivSN 05, cClassTrib 000001, NCM 01012100, base 1000.00, IS 0.00 => `CALCULADO` com CBS/IBS. | Teste real local | Integração real/smoke |
| RB-VAL-001 | Validação | API deve rejeitar entrada sem campos obrigatórios com 400 e detalhe por campo. | RNF-001 | Negativo |
| RB-VAL-002 | Validação | API deve mapear VSN-015 para erro de negócio/validação rastreável (data/tpDoc não vigente segundo calculadora). | Evidência real | Negativo |
| RB-VAL-003 | Validação | Falha de comunicação/timeout com calculadora deve retornar erro padronizado (503/502 conforme política) sem vazar detalhes internos. | RNF-002/RNF-005 | Resiliência |
| RB-VAL-004 | Validação | Operação só é persistida como concluída quando resposta da calculadora for processada e o resultado for interpretado com sucesso pelo caso de uso; inconsistências devem ser persistidas/rastreadas conforme política definida. | RF-002/RF-005 | Integração/consistência |