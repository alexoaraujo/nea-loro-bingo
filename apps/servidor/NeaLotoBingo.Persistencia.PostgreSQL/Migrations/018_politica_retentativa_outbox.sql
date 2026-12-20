-- NEA Loto Bingo Online — política limitada de retentativa e falha permanente da Outbox.
-- Aplicar somente ao banco novo; o pipeline usa PostgreSQL descartável.

BEGIN;

ALTER TABLE outbox_mensagens
    ADD COLUMN IF NOT EXISTS disponivel_em_utc TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS falha_permanente_em_utc TIMESTAMPTZ NULL;

CREATE INDEX IF NOT EXISTS ix_outbox_disponiveis_reservas
    ON outbox_mensagens (disponivel_em_utc, reservada_ate_utc, criada_em_utc, id)
    WHERE publicada_em_utc IS NULL
      AND falha_permanente_em_utc IS NULL;

COMMIT;
