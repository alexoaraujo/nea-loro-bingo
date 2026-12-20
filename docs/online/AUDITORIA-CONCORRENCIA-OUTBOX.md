# AUD-13 — Concorrência e desempenho da Outbox

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Idioma:** português do Brasil  
**Estado:** TESTE DE CONCORRÊNCIA IMPLEMENTADO; AGUARDANDO CI.

## 1. Objetivo

Verificar a reserva concorrente de mensagens da Outbox por múltiplos publicadores, garantindo que o mecanismo `FOR UPDATE SKIP LOCKED` distribua mensagens sem duplicidade.

## 2. Cenário automatizado

O teste `OutboxReservaMilMensagensEmDezPublicadoresSemDuplicidade`:
- cria 1.000 rodadas e 1.000 mensagens sintéticas no PostgreSQL descartável;
- inicia dez publicadores concorrentes;
- cada publicador solicita um lote de até 100 mensagens;
- verifica 100 mensagens em cada lote;
- verifica 1.000 identificadores distintos recebidos;
- verifica no banco que as 1.000 mensagens ficaram reservadas e sem duplicidade.

## 3. Critério de aceite

- Nenhuma mensagem pode ser entregue a dois publicadores na mesma janela de reserva.
- A soma dos lotes deve corresponder às 1.000 mensagens disponíveis.
- A quantidade de mensagens reservadas deve ser igual à quantidade de IDs distintos.
- Nenhum dado real deve ser utilizado.

## 4. Limites

Este teste valida exclusão mútua e distribuição concorrente em uma massa de 1.000 mensagens. Não mede throughput máximo, latência de broker externo, entrega pelo menos uma vez após falha de processo nem comportamento de rede entre instâncias. Essas etapas permanecem pendentes.

## 5. Preservação

A massa sintética é criada exclusivamente no PostgreSQL efêmero do CI. Neon e bancos legados não são acessados nem modificados. Produção permanece BLOQUEADA.
