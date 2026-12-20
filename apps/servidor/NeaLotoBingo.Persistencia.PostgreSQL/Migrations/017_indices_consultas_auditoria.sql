-- NEA Loto Bingo Online — alinhamento de índices com consultas auditáveis.
-- Migration aditiva: preserva registros; remove somente índices redundantes.
-- Aplicar somente após a 016 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

-- A constraint UNIQUE (rodada_id, sequencia) já mantém um índice B-tree
-- equivalente. O índice separado duplicava custo de escrita e armazenamento.
DROP INDEX IF EXISTS ix_eventos_rodada_historico;

-- Consultas de auditoria listam todas as solicitações da rodada em ordem
-- cronológica, sem filtrar por cartela.
CREATE INDEX IF NOT EXISTS ix_marcacao_manual_rodada_data
    ON solicitacoes_marcacao_manual (rodada_id, criada_em_utc DESC, id DESC);

CREATE INDEX IF NOT EXISTS ix_reivindicacoes_rodada_data
    ON reivindicacoes_ganhador (rodada_id, criada_em_utc DESC, id DESC);

-- A consulta de auditoria de sala usa sala_id e desempata por id.
-- Substitui o índice anterior, que não incluía a coluna de desempate.
DROP INDEX IF EXISTS ix_eventos_sala_sala_data;
CREATE INDEX IF NOT EXISTS ix_eventos_sala_sala_data_id
    ON eventos_sala (sala_id, ocorrido_em_utc DESC, id DESC);

COMMIT;
