# AUD-21 — Outbox sem destinatários não consome tentativas

**Estado inicial:** correção e teste adicionados; aguardando CI.

## Problema identificado

O publicador tratava uma rodada sem jogadores conectados como falha de publicação. Como cada reserva incrementa o contador de tentativas, uma ausência prolongada de participantes poderia levar uma mensagem válida à falha permanente, embora nenhum envio tivesse sido tentado.

## Correção

- Criado `AdiarSemDestinatariosAsync`.
- A reserva é liberada pelo mesmo publicador que a possui.
- A mensagem recebe nova disponibilidade após cinco segundos.
- Os contadores total e do ciclo são decrementados para neutralizar a reserva sem tentativa de entrega.
- Nenhum erro de publicação é registrado e nenhuma mensagem é excluída.
- O publicador SignalR usa esse caminho quando não há participantes ativos.

## Teste

`OutboxSemDestinatariosAdiaMensagemSemConsumirTentativas` verifica que:
1. a mensagem é reservada;
2. a ausência de destinatários libera a reserva;
3. os contadores total e do ciclo retornam ao valor anterior;
4. a mensagem não é reservável antes do prazo;
5. após cinco segundos, volta à fila com a primeira tentativa efetiva.

## Critérios de aceite

- [ ] Mensagem sem destinatários não consome tentativas.
- [ ] Reserva é liberada sem permitir ação de publicador diferente.
- [ ] Mensagem volta a ficar disponível após o prazo.
- [ ] Suíte integral de CI aprovada.

**Production: HOLD.**
