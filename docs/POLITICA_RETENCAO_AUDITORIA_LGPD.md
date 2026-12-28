# Política de Retenção e Privacidade (LGPD) — Auditoria de Autenticação

> Documento complementar ao [ADR-0010](ADR/0010-auditoria-persistida.md). Define diretrizes operacionais para a tabela de auditoria de decisões de autenticação (`RegistrosAuditoriaAuth`) no MVP do projeto **Fulanos Transportes**.

## 1. Dados Armazenados e Minimização (Art. 6º, III — LGPD)
A auditoria registra apenas metadados técnicos necessários para rastreabilidade de segurança:
- Data/hora UTC do evento;
- Identificador lógico do cliente (ex.: `cliente-consulta`, `legacy-api-key`) — **sem PII**;
- Escopo exigido, método HTTP, rota e código de status (`200`/`401`/`403`);
- Motivo padronizado da decisão (ex.: `chave_expirada`, `escopo_insuficiente`).

**Proibido armazenar:** API keys em texto puro, hashes reversíveis, tokens, cookies, cabeçalhos `Authorization` completos ou dados pessoais de clientes finais.

## 2. Retenção Recomendada por Ambiente
| Ambiente | Prazo sugerido | Ação após vencimento |
| :--- | :--- | :--- |
| **Desenvolvimento / Local** | 7 dias | Limpeza manual ou recriação do banco Docker |
| **CI / Testes Automatizados** | Efêmero (por execução) | Containers destruídos com `docker compose down -v` |
| **Homologação / Produção (referência)** | 90 dias (operacional) / até 180 dias (segurança) | Expurgo programado (job diário ou política de particionamento) |

## 3. Segurança e Controle de Acesso
- O endpoint `GET /api/v1/auditoria` exige o escopo explícito `auditoria:consultar` (clientes sem escopo recebem `403 Forbidden`).
- Falha na escrita da auditoria opera em modo *fail-open* (não derruba o fluxo principal, mas gera alerta em log estruturado).

## 4. Evoluções Futuras (fora do escopo do MVP)
- Implementar job agendado de expurgo automático respeitando a janela configurada por ambiente.
- Anonimização/agregação de registros antigos para relatórios históricos.
