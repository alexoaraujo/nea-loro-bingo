# AUD-20 — Recuperação da trilha de eventos e autenticação SignalR

**Estado inicial:** testes adicionados; aguardando execução do CI.  
**Escopo:** PostgreSQL 18 efêmero e negociação HTTP do Hub SignalR no TestServer.

## Objetivos

Comprovar que um cliente pode recuperar eventos após desconexão usando cursor de sequência, sem lacunas ou duplicidades, e que a negociação do Hub SignalR exige autenticação.

## Testes

- `RecuperacaoDeEventosEmPaginasNaoPerdeNemDuplicaEventos`: cria rodada, transições e 20 bolas; recupera 23 eventos em páginas de sete, avançando pelo último cursor recebido; exige sequência contínua 1–23, IDs distintos e página vazia após o fim.
- `HubSignalRExigeAutenticacaoNaNegociacao`: negociação anônima recebe 401.
- `HubSignalRAceitaNegociacaoDeUsuarioAutenticado`: usuário autenticado recebe 200 na negociação.

## Critérios de aceite

- [ ] Recuperação paginada sem lacunas ou duplicidades.
- [ ] Cursor final não repete eventos.
- [ ] Hub SignalR nega negociação anônima.
- [ ] Hub SignalR aceita usuário autenticado.
- [ ] Suíte integral de CI aprovada.

## Limites

Os testes cobrem recuperação via API e autorização de negociação, mas não simulam perda real de rede em navegador, reconexão automática do cliente React, transporte WebSocket em dispositivos móveis, latência nem entrega ponta a ponta. Esses itens permanecem na homologação E2E.

**Production: HOLD.**
