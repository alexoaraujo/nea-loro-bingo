# AUD-19 — Reativação administrativa auditável da Outbox

**Estado:** aprovado no CI. Run 50563456608 — SUCCESS; persistência 50/50, domínio 36/36 e API HTTP 11/11, total 97/97.  
**Escopo:** reativação explícita de mensagens em falha permanente, com trilha imutável.

## Política

Uma mensagem terminal não volta à fila automaticamente. Somente Administrador pode reativá-la, informando justificativa entre 10 e 500 caracteres. Cada mensagem admite no máximo três reativações administrativas.

## Integridade e rastreabilidade

- Migration 019 cria `tentativas_ciclo`, preservando `tentativas` como contador histórico acumulado.
- A reativação zera somente o contador do ciclo, mantém o total histórico e libera a mensagem para uma nova tentativa.
- A operação e o registro de auditoria são gravados na mesma transação.
- A tabela `outbox_reprocessamentos` registra mensagem, administrador, justificativa, tentativas anteriores e data.
- Gatilhos impedem UPDATE, DELETE e TRUNCATE da trilha de reativações.
- A API permite consultar o histórico de reativações.
- Nenhuma mensagem é apagada.

## Endpoints

- `POST /api/v1/operacao/outbox/{mensagemId}/reativacoes`
- `GET /api/v1/operacao/outbox/{mensagemId}/reativacoes`

Ambos exigem papel Administrador. Jogador e Auditor recebem 403 no endpoint de reativação.

## Testes

`ReativacaoOutboxPreservaTentativasTotaisERegistraAuditoriaImutavel` comprova:
1. mensagem atinge falha permanente;
2. administrador reativa com justificativa;
3. total de tentativas permanece preservado e ciclo reinicia;
4. registro de auditoria contém ator, justificativa e tentativas anteriores;
5. mensagem volta a ser reservável;
6. tentativa de reativar mensagem que não está em falha terminal é recusada.

## Critérios de aceite

- [x] Migration 019 aprovada no PostgreSQL 18 efêmero.
- [x] Reativação transacional aprovada.
- [x] Auditoria imutável aprovada.
- [x] Controle de autorização HTTP aprovado.
- [x] Suíte integral do CI aprovada: 50 persistência + 36 domínio + 11 HTTP = 97/97.

## Limites

O limite de três reativações é provisório e deverá ser homologado. Ainda faltam procedimento operacional, aprovação em dupla para reativação em produção, alertas e integração com monitoramento externo. Não executar reativação manual em Neon antes da homologação e autorização.

**Migration 019 aprovada apenas no PostgreSQL 18 efêmero; não aplicada ao Neon. Production: HOLD.**
