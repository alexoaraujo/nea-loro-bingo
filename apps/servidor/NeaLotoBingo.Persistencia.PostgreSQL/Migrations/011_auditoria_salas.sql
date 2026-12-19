-- NEA Loto Bingo Online — auditoria das alterações de estado das salas.
-- Aplicar exclusivamente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS eventos_sala (
    id UUID PRIMARY KEY,
    sala_id UUID NOT NULL REFERENCES salas(id) ON DELETE RESTRICT,
    estado_anterior VARCHAR(10) NOT NULL
        CHECK (estado_anterior IN ('ATIVA', 'INATIVA')),
    estado_novo VARCHAR(10) NOT NULL
        CHECK (estado_novo IN ('ATIVA', 'INATIVA')),
    ator_sub VARCHAR(160) NOT NULL,
    ocorrido_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT ck_evento_sala_ator_nao_vazio
        CHECK (length(trim(ator_sub)) > 0),
    CONSTRAINT ck_evento_sala_estado_alterado
        CHECK (estado_anterior <> estado_novo)
);

CREATE INDEX IF NOT EXISTS ix_eventos_sala_sala_data
    ON eventos_sala (sala_id, ocorrido_em_utc DESC);

COMMIT;
