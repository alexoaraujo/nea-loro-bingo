-- NEA Loto Bingo Online — Outbox transacional.
-- Aplicar somente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS outbox_mensagens (
    id UUID PRIMARY KEY,
    agregado_id UUID NOT NULL,
    tipo_evento VARCHAR(80) NOT NULL,
    conteudo_json JSONB NOT NULL,
    criada_em_utc TIMESTAMPTZ NOT NULL,
    publicada_em_utc TIMESTAMPTZ NULL,
    tentativas INTEGER NOT NULL DEFAULT 0 CHECK (tentativas >= 0),
    ultimo_erro TEXT NULL,
    CONSTRAINT fk_outbox_rodada FOREIGN KEY (agregado_id)
        REFERENCES rodadas(id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS ix_outbox_pendentes
    ON outbox_mensagens (criada_em_utc, id)
    WHERE publicada_em_utc IS NULL;

COMMIT;
