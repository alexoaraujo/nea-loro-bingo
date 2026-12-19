-- NEA Loto Bingo Online — reserva concorrente da Outbox.
-- Aplicar somente no banco novo nea_loto_bingo.

BEGIN;

ALTER TABLE outbox_mensagens
    ADD COLUMN IF NOT EXISTS reservada_ate_utc TIMESTAMPTZ NULL,
    ADD COLUMN IF NOT EXISTS reservada_por VARCHAR(120) NULL;

CREATE INDEX IF NOT EXISTS ix_outbox_reservas_expiradas
    ON outbox_mensagens (reservada_ate_utc, criada_em_utc)
    WHERE publicada_em_utc IS NULL;

COMMIT;
