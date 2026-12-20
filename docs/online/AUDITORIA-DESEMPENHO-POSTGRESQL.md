# AUD-12 — Auditoria de desempenho PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Idioma:** português do Brasil  
**Estado:** TESTE SINTÉTICO DE 50 MIL EVENTOS APROVADO NO CI; CENÁRIOS ADICIONAIS PENDENTES.

## 1. Objetivo

Validar o plano de execução de uma consulta crítica de recuperação do histórico de uma rodada, usando PostgreSQL real e massa sintética de alta cardinalidade. O teste não usa dados reais nem conecta ao Neon.

## 2. Cenário implementado

O teste `HistoricoDeRodadaComAltaCardinalidadeUsaIndiceOrdenado`:
- cria uma rodada descartável;
- insere 50.000 eventos sintéticos nessa rodada;
- executa `ANALYZE eventos_rodada`;
- executa `EXPLAIN (ANALYZE, BUFFERS, COSTS, FORMAT TEXT)`;
- consulta os últimos 50 eventos por sequência;
- exige `Index Scan`, o índice `uq_eventos_rodada_sequencia` e estatísticas de buffers.

A asserção não impõe limite fixo de milissegundos, pois isso produziria falsos negativos em executores compartilhados de CI. O foco é comprovar que o plano usa o índice ordenado e evita varredura e ordenação integral da tabela.

## 3. Evidência de execução

- Workflow: Testes do servidor .NET.
- Run: `50560539917`.
- Commit testado: `cd7c9327e45df665f7520941375d912a5c9ee31e`.
- Resultado: **SUCCESS**.
- Persistência PostgreSQL: **44/44** (inclui o ensaio de 50.000 eventos e a asserção do plano).
- Domínio: **36/36**.
- API HTTP: **7/7**.
- Total: **87/87 testes aprovados**.
- Compilações: zero avisos e zero erros.

O teste comprovou por asserção automatizada que a consulta de histórico utiliza `Index Scan` sobre `uq_eventos_rodada_sequencia` e retorna os 50 eventos mais recentes. O teste também executou `EXPLAIN (ANALYZE, BUFFERS)`; a saída detalhada não é publicada no resumo do workflow, portanto nenhum valor de latência ou de buffers é declarado neste documento.

## 4. Limites do teste

- A massa de 50 mil eventos cobre a consulta de histórico de transições.
- Ainda não representa a distribuição real de jogadores, cartelas, bolas, solicitações manuais, reivindicações ou Outbox.
- Não é um benchmark de capacidade máxima, latência de ponta a ponta ou concorrência.
- O plano pode variar conforme versão, estatísticas e volume; qualquer regressão será avaliada com evidência do plano completo.

## 5. Próximos ensaios

1. Medir listagens cronológicas de marcação manual e reivindicações com dados relacionais válidos.
2. Medir reserva e publicação concorrente da Outbox.
3. Medir apuração de ganhadores para diferentes quantidades de cartelas e bolas.
4. Avaliar custo de INSERT e armazenamento dos índices.
5. Executar testes concorrentes e repetir com volumes de 10 mil, 50 mil e 250 mil eventos.
6. Registrar plano, buffers, tempo observado e versão PostgreSQL por execução.

## 6. Preservação

A massa é criada somente no PostgreSQL efêmero do CI. Nenhuma migration é aplicada ao Neon; nenhum banco legado é acessado ou alterado. Não há alteração de dados de clientes.

**Produção permanece BLOQUEADA até homologação formal.**
