# AUD-15 — Recuperação da Outbox após interrupção

**Estado:** aprovado no CI. Run 50561814139 — SUCCESS; commit de teste 7af1bf0e7370648facfbd4581eb22333a0749020.  
**Escopo:** PostgreSQL 18 descartável, mensagens sintéticas e concorrência de reserva.

## Cenário verificado pelo teste

O teste ReservaExpiradaPermiteRecuperacaoEImpedeConfirmacaoDoPublicadorAntigo executa:

1. grava uma bola e sua mensagem Outbox na mesma operação transacional já coberta pelos testes de persistência;
2. reserva a mensagem com um publicador identificado;
3. tenta reservá-la por outro publicador antes do vencimento e exige que não seja entregue;
4. avança o relógio lógico para depois da expiração e reserva a mesma mensagem por outro publicador;
5. verifica o incremento do contador de tentativas;
6. tenta confirmar e registrar falha com a identidade antiga, exigindo rejeição;
7. confirma a mensagem com o publicador que detém a reserva atual;
8. verifica que a mensagem confirmada não volta a ser reservada.

## Invariantes

- Reserva ativa impede aquisição simultânea por outro publicador.
- Reserva expirada permite recuperação automática.
- A identidade da reserva funciona como proteção contra confirmação obsoleta.
- Somente o publicador que detém a reserva atual pode confirmar ou liberar a mensagem.
- Mensagem confirmada não volta à fila de publicação.

## Critério de aceite

- [x] Compilação do projeto de testes.
- [x] Teste de recuperação aprovado em PostgreSQL 18.
- [x] Suíte integral de persistência aprovada: 46/46.
- [x] Evidência do run e do commit registrados neste documento e no índice.

## Limites

O teste simula a interrupção por meio de uma reserva não concluída e avanço controlado do relógio; não mata processo real nem simula queda de host/rede. Também não comprova entrega exatamente uma vez: o contrato continua sendo pelo menos uma vez, com deduplicação pelo identificador do evento no consumidor.

**PRODUCTION: HOLD.**
