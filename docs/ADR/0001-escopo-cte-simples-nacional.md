# ADR-0001 — Escopo fiscal do MVP: Simples Nacional + CT-e (57)

- Status: Aceito (planejamento)
- Data: 2026-12-17

## Contexto
O projeto precisa integrar com calculadora oficial da Receita Federal (Simples Nacional) para operação de frete da transportadora fictícia Fulanos Transportes. A investigação local mostrou que o contrato suporta tpDocs (incluindo 57/91) mas a habilitação é parametrizada por vigência na base local.

## Evidências
- `api-docs` local expõe `nao-assistido` com tpDoc 55/65/57/67/63/93/62/91 no schema.
- Base local (`V0074`, app 1.0.2) tem vigência de cálculo iniciando em 2027-01-01 para tpDocs suportados.
- Atividade `05` (transporte intermunicipal/interestadual de carga/passageiros) é admissível para tpDoc 57.
- Chamada real com `tpDoc=57`, `data=2027-01-01`, `cAtivSN=05`, `cClassTrib=000001`, `ncm=01012100` retornou 200 `CALCULADO`.

## Decisão
- Adotar **Simples Nacional**.
- Adotar **CT-e (`tpDoc=57`)** como documento alvo do MVP.
- Usar endpoint `nao-assistido`.
- Tratar data como campo explícito e validar/mapear VSN-015 (não vigente).
- Não inventar alíquotas/classificações fiscais; recebê-las explicitamente no MVP.

## Consequências
- Positivo: aderência ao domínio de transporte e evidência técnica real.
- Negativo: dependência de vigência/base e complexidade de payload fiscal.
- Mitigação: documentação de limitações, testes negativos/contrato, gateway isolado.