-- NEA Loto Bingo Online — trilha imutável de transições da rodada.
-- Aplicar somente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS eventos_rodada (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL REFERENCES rodadas(id) ON DELETE RESTRICT,
    sequencia INTEGER NOT NULL CHECK (sequencia >= 1),
    tipo_evento VARCHAR(80) NOT NULL,
    estado_anterior VARCHAR(16) NULL,
    estado_novo VARCHAR(16) NOT NULL,
    motivo TEXT NOT NULL,
    ator_referencia VARCHAR(120) NOT NULL,
    ocorrido_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT uq_eventos_rodada_sequencia UNIQUE (rodada_id, sequencia)
);

CREATE INDEX IF NOT EXISTS ix_eventos_rodada_historico
    ON eventos_rodada (rodada_id, sequencia);

COMMIT;
