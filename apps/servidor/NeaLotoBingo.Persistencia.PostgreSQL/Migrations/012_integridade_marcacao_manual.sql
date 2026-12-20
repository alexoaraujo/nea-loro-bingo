-- NEA Loto Bingo Online — integridade da marcação manual.
-- Impede associar uma bola de outra rodada à solicitação.
-- Aplicar somente após a migration 011 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

-- A referência composta (rodada_id, id) precisa de unicidade própria.
-- Embora id seja PK global, PostgreSQL exige índice UNIQUE para a lista
-- exata de colunas referenciada pela FK composta das migrations 012 e 013.
-- O índice é aditivo e não altera registros.
CREATE UNIQUE INDEX IF NOT EXISTS uq_bolas_sorteadas_rodada_id
    ON bolas_sorteadas (rodada_id, id);

ALTER TABLE solicitacoes_marcacao_manual
    DROP CONSTRAINT IF EXISTS fk_marcacao_manual_bola;

ALTER TABLE solicitacoes_marcacao_manual
    DROP CONSTRAINT IF EXISTS fk_marcacao_manual_bola_rodada;

ALTER TABLE solicitacoes_marcacao_manual
    ADD CONSTRAINT fk_marcacao_manual_bola_rodada
    FOREIGN KEY (rodada_id, bola_id)
    REFERENCES bolas_sorteadas (rodada_id, id)
    ON DELETE RESTRICT;

COMMIT;
