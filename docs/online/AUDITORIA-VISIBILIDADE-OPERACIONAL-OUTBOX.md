# AUD-18 — Visibilidade operacional e consulta de falhas permanentes da Outbox

**Estado:** aprovado no CI. Run 50563198884 — SUCCESS; persistência 49/49, domínio 36/36 e API HTTP 9/9, total 94/94.  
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

- [x] Resumo operacional consulta PostgreSQL.
- [x] Listagem de falhas permanentes respeita limite e ordenação.
- [x] Jogador recebe 403.
- [x] Auditor recebe 403.
- [x] Política Administrador registrada; consulta ao banco depende de integração autorizada na homologação.
- [x] Suíte integral aprovada: 49 persistência + 36 domínio + 9 HTTP = 94/94.

## Limites

Ainda não há reprocessamento manual, exclusão de falhas, alerta, dashboard, métrica exportada, histórico de reprocessamento nem trilha de autorização para reativação. A consulta é somente leitura. Mensagens não são apagadas nem reativadas automaticamente.

**Neon sem alterações. Production: HOLD.**
