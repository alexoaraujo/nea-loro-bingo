# AUD-18 — Visibilidade operacional e consulta de falhas permanentes da Outbox

**Estado inicial:** implementação e testes adicionados; aguardando execução do CI.  
**Escopo:** consultas administrativas de leitura; PostgreSQL 18 efêmero.

## Implementação

O repositório Outbox agora fornece:
- resumo com total pendente, reservas ativas, mensagens disponíveis, falhas permanentes e data da mensagem pendente mais antiga;
- listagem paginada (limite máximo 500) das mensagens em falha permanente, com tipo de evento, agregado, tentativas, último erro e data terminal.

A API expõe:
- `GET /api/v1/operacao/outbox/resumo`
- `GET /api/v1/operacao/outbox/falhas-permanentes?limite=100`

Ambas exigem papel **administrador**. O papel auditor não recebe o conteúdo dos erros operacionais, que pode conter detalhes internos. Jogadores e operadores também não possuem acesso a esses endpoints.

## Testes

- Teste de integração cria uma mensagem, força falha permanente com limite de uma tentativa e confirma que o resumo e a listagem recuperam o estado e os metadados corretos.
- Testes HTTP verificam que jogador e auditor recebem 403 nas rotas administrativas.

## Critérios de aceite

- [ ] Resumo operacional consulta PostgreSQL.
- [ ] Listagem de falhas permanentes respeita limite e ordenação.
- [ ] Jogador recebe 403.
- [ ] Auditor recebe 403.
- [ ] Administrador autorizado é aceito pelo mecanismo de política; integração com banco real será coberta em homologação.
- [ ] Suíte integral de CI aprovada.

## Limites

Ainda não há reprocessamento manual, exclusão de falhas, alerta, dashboard, métrica exportada, histórico de reprocessamento nem trilha de autorização para reativação. A consulta é somente leitura. Mensagens não são apagadas nem reativadas automaticamente.

**Neon sem alterações. Production: HOLD.**
