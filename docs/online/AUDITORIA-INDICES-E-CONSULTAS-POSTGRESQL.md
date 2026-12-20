# AUD-11 — Auditoria de índices e consultas PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Escopo:** índices existentes, padrões SQL dos repositórios, cobertura das consultas de histórico e remoção de redundâncias.  
**Estado:** MIGRATION 017 IMPLEMENTADA; CI 270 APROVADO; EXPLAIN COM CARGA REAL PENDENTE.  
**Idioma:** português do Brasil.

## 1. Método e limites

Foram revisadas as migrations 001–017 e os comandos SQL dos repositórios de sorteio, Outbox, cartelas, apuração, marcação manual, reivindicações, eventos de rodada, salas e painel público.

A revisão é estática, complementada por teste de catálogo `pg_indexes` no PostgreSQL 18 efêmero. Não foi executado EXPLAIN ANALYZE com volume representativo, porque o Neon permanece vazio e não há base de homologação com dados sintéticos de carga aprovada.

## 2. Cobertura confirmada

- Bolas: chaves únicas por rodada/sequência e rodada/número; índice por rodada/data; leitura de histórico por rodada/sequência.
- Idempotência: chave primária por rodada/chave; FK composta para bola da mesma rodada.
- Eventos de rodada: unicidade por rodada/sequência; recuperação ordenada usa esse índice.
- Outbox: índice parcial de mensagens não publicadas e índice de reservas expiradas.
- Participantes: chave por rodada/usuário e índice parcial de participantes ativos por usuário/rodada.
- Cartelas: índice por rodada/usuário/estado; números por cartela e índice para busca por número.
- Apuração: índices para ganhadores por usuário/data e etapas por rodada/estado/ordem.
- Salas: índices para listagem por estado/acesso/nome e rodadas por sala/data.
- Auditoria manual e reivindicações: índices existentes por rodada/cartela/data.
- Eventos de sala: índice por sala/data e desempate por identificador após a migration 017.

## 3. Achados e correções

### AUD-11-01 — índice redundante em eventos de rodada
A tabela `eventos_rodada` já possui a constraint UNIQUE `(rodada_id, sequencia)`, que mantém índice B-tree utilizável pela consulta de histórico. O índice `ix_eventos_rodada_historico` repetia exatamente as mesmas colunas e ordem.

**Correção:** migration `017_indices_consultas_auditoria.sql` remove `ix_eventos_rodada_historico`. A unicidade e a cobertura de consulta continuam asseguradas pela constraint única.

### AUD-11-02 — listagem de auditoria por rodada
Os repositórios de marcações e reivindicações filtram por `rodada_id` e ordenam por `criada_em_utc DESC, id DESC`. Os índices existentes começavam por rodada e cartela; não forneciam a ordem cronológica para a listagem completa da rodada sem ordenação adicional.

**Correção:** migration 017 cria:
- `ix_marcacao_manual_rodada_data`;
- `ix_reivindicacoes_rodada_data`.

Os índices antigos por rodada/cartela são mantidos para consultas e integridade por cartela.

### AUD-11-03 — histórico de eventos de sala
A consulta filtra por `sala_id` e ordena por `ocorrido_em_utc DESC, id DESC`. O índice anterior não incluía o desempate por identificador.

**Correção:** migration 017 substitui `ix_eventos_sala_sala_data` por `ix_eventos_sala_sala_data_id` com as três colunas e direções correspondentes.

## 4. Migration e teste

Arquivo: `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/017_indices_consultas_auditoria.sql`.

O teste `IndicesDeAuditoriaCobremListagensPorRodadaEOrdemCronologica` consulta `pg_indexes`, confirma os três índices novos e a ausência dos dois índices removidos.

## 5. Evidência de CI

### Run 270
- ID: `50558602417`
- Commit: `5287b1812d66c6cdbde4463247a0be10aaf7cdcc`
- Resultado: **SUCCESS**.
- Persistência PostgreSQL: 43/43.
- Domínio: 36/36.
- API HTTP: 7/7.
- Total: **86/86 testes aprovados**.
- Compilações: zero avisos e zero erros.

## 6. Pendências de desempenho

- Criar massa sintética representativa para rodadas, cartelas, bolas, participantes, eventos, Outbox, marcações e reivindicações.
- Executar `EXPLAIN (ANALYZE, BUFFERS)` para cada consulta crítica, com estatísticas atualizadas.
- Medir latência, leituras de buffer, linhas estimadas versus reais, ordenações e uso de índices.
- Medir custo de escrita e armazenamento dos índices, especialmente os índices compostos novos.
- Ajustar somente com evidência de carga; não remover índices necessários a FKs ou consultas de domínio.

## 7. Preservação e produção

A migration 017 remove apenas índices redundantes e cria índices de consulta. Não altera nem apaga dados. Foi validada no PostgreSQL 18 efêmero. Não foi aplicada ao Neon nem a bancos legados.

**Produção permanece BLOQUEADA até homologação formal.**
