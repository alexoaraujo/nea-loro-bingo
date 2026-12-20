-- NEA Loto Bingo Online — correspondência entre bola, sequência e resultado registrado.
-- Migration aditiva: pré-valida dados existentes e não os altera automaticamente.
-- Aplicar somente após a 014 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
          FROM solicitacoes_marcacao_manual m
          JOIN bolas_sorteadas b
            ON b.rodada_id = m.rodada_id
           AND b.id = m.bola_id
         WHERE m.resultado = 'ACEITA'
           AND (b.numero <> m.numero OR b.sequencia <> m.sequencia_bola)
    ) THEN
        RAISE EXCEPTION
            'Migration 015 bloqueada: há marcações aceitas cuja bola, número ou sequência não correspondem. Auditar os registros antes de prosseguir.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM ganhadores g
          JOIN bolas_sorteadas b
            ON b.rodada_id = g.rodada_id
           AND b.id = g.bola_id
         WHERE b.sequencia <> g.sequencia_bola
    ) THEN
        RAISE EXCEPTION
            'Migration 015 bloqueada: há ganhadores com sequência diferente da bola persistida.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM etapas_premiacao_rodada e
          JOIN bolas_sorteadas b
            ON b.rodada_id = e.rodada_id
           AND b.id = e.bola_id
         WHERE e.estado = 'ENCERRADA'
           AND b.sequencia <> e.sequencia_bola
    ) THEN
        RAISE EXCEPTION
            'Migration 015 bloqueada: há etapas encerradas com sequência diferente da bola vinculada.'
            USING ERRCODE = '23514';
    END IF;
END;
$$;

CREATE UNIQUE INDEX IF NOT EXISTS uq_bolas_rodada_id_sequencia
    ON bolas_sorteadas (rodada_id, id, sequencia);

CREATE UNIQUE INDEX IF NOT EXISTS uq_bolas_rodada_id_numero_sequencia
    ON bolas_sorteadas (rodada_id, id, numero, sequencia);

ALTER TABLE solicitacoes_marcacao_manual
    DROP CONSTRAINT IF EXISTS fk_marcacao_manual_bola_numero_sequencia;
ALTER TABLE solicitacoes_marcacao_manual
    ADD CONSTRAINT fk_marcacao_manual_bola_numero_sequencia
    FOREIGN KEY (rodada_id, bola_id, numero, sequencia_bola)
    REFERENCES bolas_sorteadas (rodada_id, id, numero, sequencia)
    ON DELETE RESTRICT;

ALTER TABLE ganhadores
    DROP CONSTRAINT IF EXISTS fk_ganhador_bola_sequencia;
ALTER TABLE ganhadores
    ADD CONSTRAINT fk_ganhador_bola_sequencia
    FOREIGN KEY (rodada_id, bola_id, sequencia_bola)
    REFERENCES bolas_sorteadas (rodada_id, id, sequencia)
    ON DELETE RESTRICT;

ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS fk_etapa_bola_sequencia;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT fk_etapa_bola_sequencia
    FOREIGN KEY (rodada_id, bola_id, sequencia_bola)
    REFERENCES bolas_sorteadas (rodada_id, id, sequencia)
    ON DELETE RESTRICT;

COMMIT;
