# AUD-13 — Concorrência e desempenho da Outbox

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Idioma:** português do Brasil  
**Estado:** PRIMEIRA EXECUÇÃO IDENTIFICOU CONTAMINAÇÃO ENTRE DADOS SINTÉTICOS DE TESTES; ISOLAMENTO CORRIGIDO; NOVO CI EM ANDAMENTO.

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

## 3. Falha encontrada e correção

A primeira execução (run `50560774139`) falhou porque o banco efêmero é compartilhado pelos testes da mesma classe e a consulta de reserva da Outbox seleciona globalmente as mensagens pendentes mais antigas. Trinta mensagens criadas por testes anteriores foram reservadas antes de parte das mil mensagens sintéticas; o teste esperava 1.000, mas recebeu 970 mensagens do conjunto sintético.

**Causa raiz:** isolamento insuficiente da massa de teste, não falha do mecanismo `SKIP LOCKED`.

**Correção aplicada:** as mensagens sintéticas deste cenário recebem `criada_em_utc` em 2000-01-01, anterior às mensagens dos demais cenários, mantendo `agoraUtc` atual para avaliar corretamente as reservas. Assim, a ordenação determinística faz com que o conjunto isolado seja selecionado primeiro, sem alterar ou apagar mensagens de outros testes.

Novo commit corretivo: `9d72cc1a5638ff2d27de6f484eed5afc2a1dd3ff`. A nova execução CI está pendente.

## 4. Critério de aceite

- Nenhuma mensagem pode ser entregue a dois publicadores na mesma janela de reserva.
- A soma dos lotes deve corresponder às 1.000 mensagens disponíveis.
- A quantidade de mensagens reservadas deve ser igual à quantidade de IDs distintos.
- Nenhum dado real deve ser utilizado.

## 5. Limites

Este teste valida exclusão mútua e distribuição concorrente em uma massa de 1.000 mensagens. Não mede throughput máximo, latência de broker externo, entrega pelo menos uma vez após falha de processo nem comportamento de rede entre instâncias. Essas etapas permanecem pendentes.

## 6. Preservação

A massa sintética é criada exclusivamente no PostgreSQL efêmero do CI. Neon e bancos legados não são acessados nem modificados. Produção permanece BLOQUEADA.
