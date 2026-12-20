# AUD-21 — Outbox sem destinatários não consome tentativas

**Estado:** aprovado no CI. Run 50564224188 — SUCCESS; persistência 52/52, domínio 36/36 e API HTTP 13/13, total 101/101.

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

- [x] Mensagem sem destinatários não consome tentativas.
- [x] Reserva é liberada sem permitir ação de publicador diferente.
- [x] Mensagem volta a ficar disponível após o prazo.
- [x] Suíte integral aprovada: 52 persistência + 36 domínio + 13 HTTP = 101/101.

**Production: HOLD.**


## Registro de falha e correção — primeira execução CI

- Run 50564095859: suíte de persistência 51/52; falhou somente a comparação exata do instante de disponibilidade.
- Causa raiz: PostgreSQL TIMESTAMPTZ armazena microssegundos, enquanto DateTimeOffset mantém precisão de ticks de 100 ns. A diferença observada foi de 100 ns; o comportamento de adiamento e os contadores estavam corretos.
- Correção: comparar o instante na precisão de milissegundos, sem exigir precisão que o banco não armazena.
- Correção validada no run 50564224188 — SUCCESS; 101/101 testes aprovados.
