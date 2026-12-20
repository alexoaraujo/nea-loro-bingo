# AUD-20 — Recuperação da trilha de eventos e autenticação SignalR

**Estado:** aprovado no CI. Run 50563874710 — SUCCESS; persistência 51/51, domínio 36/36 e API HTTP 13/13, total 100/100.  
**Escopo:** PostgreSQL 18 efêmero e negociação HTTP do Hub SignalR no TestServer.

## Objetivos

Comprovar que um cliente pode recuperar eventos após desconexão usando cursor de sequência, sem lacunas ou duplicidades, e que a negociação do Hub SignalR exige autenticação.

## Testes

- `RecuperacaoDeEventosEmPaginasNaoPerdeNemDuplicaEventos`: cria rodada, transições e 20 bolas; recupera 23 eventos em páginas de sete, avançando pelo último cursor recebido; exige sequência contínua 1–23, IDs distintos e página vazia após o fim.
- `HubSignalRExigeAutenticacaoNaNegociacao`: negociação anônima recebe 401.
- `HubSignalRAceitaNegociacaoDeUsuarioAutenticado`: usuário autenticado recebe 200 na negociação.

## Critérios de aceite

- [x] Recuperação paginada sem lacunas ou duplicidades.
- [x] Cursor final não repete eventos.
- [x] Hub SignalR nega negociação anônima (401).
- [x] Hub SignalR aceita usuário autenticado (200).
- [x] Suíte integral aprovada: 51 persistência + 36 domínio + 13 HTTP = 100/100.

## Limites

Os testes cobrem recuperação via API e autorização de negociação, mas não simulam perda real de rede em navegador, reconexão automática do cliente React, transporte WebSocket em dispositivos móveis, latência nem entrega ponta a ponta. Esses itens permanecem na homologação E2E.

**Production: HOLD.**


## Registro de falha e correção — primeira execução CI

- Run 50563753621: persistência e domínio passaram; a suíte HTTP registrou 12/13.
- Falha: `HubSignalRAceitaNegociacaoDeUsuarioAutenticado` esperava 200, mas recebeu 405 Method Not Allowed.
- Causa raiz: o teste usou GET para a rota de negociação SignalR. O protocolo exige POST; a falha estava no método HTTP do teste, não na autorização do Hub.
- Correção: as duas verificações de negociação agora usam POST. Correção validada no run 50563874710 — SUCCESS; o POST autenticado recebeu 200 e o anônimo recebeu 401.
