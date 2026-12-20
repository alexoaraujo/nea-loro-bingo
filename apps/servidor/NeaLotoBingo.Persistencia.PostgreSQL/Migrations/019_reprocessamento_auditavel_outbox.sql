-- NEA Loto Bingo Online — reativação administrativa auditável da Outbox.
-- Preserva o contador histórico de tentativas e reinicia somente o ciclo de retentativa.

BEGIN;

ALTER TABLE outbox_mensagens
    ADD COLUMN IF NOT EXISTS tentativas_ciclo INTEGER NULL;

UPDATE outbox_mensagens
   SET tentativas_ciclo = tentativas
 WHERE tentativas_ciclo IS NULL;

ALTER TABLE outbox_mensagens
    ALTER COLUMN tentativas_ciclo SET DEFAULT 0,
    ALTER COLUMN tentativas_ciclo SET NOT NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
         WHERE conname = 'ck_outbox_tentativas_ciclo'
           AND conrelid = 'outbox_mensagens'::regclass
    ) THEN
        ALTER TABLE outbox_mensagens
            ADD CONSTRAINT ck_outbox_tentativas_ciclo
            CHECK (tentativas_ciclo >= 0);
    END IF;
END;
$$;

CREATE TABLE IF NOT EXISTS outbox_reprocessamentos (
    id UUID PRIMARY KEY,
    mensagem_id UUID NOT NULL
        REFERENCES outbox_mensagens(id) ON DELETE RESTRICT,
    ator_sub VARCHAR(160) NOT NULL,
    motivo VARCHAR(500) NOT NULL CHECK (length(trim(motivo)) >= 10),
    tentativas_anteriores INTEGER NOT NULL CHECK (tentativas_anteriores >= 1),
    reativada_em_utc TIMESTAMPTZ NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_outbox_reprocessamentos_mensagem_data
    ON outbox_reprocessamentos (mensagem_id, reativada_em_utc, id);

DROP TRIGGER IF EXISTS ct_outbox_reprocessamentos_imutavel_linhas
    ON outbox_reprocessamentos;
CREATE TRIGGER ct_outbox_reprocessamentos_imutavel_linhas
BEFORE UPDATE OR DELETE ON outbox_reprocessamentos
FOR EACH ROW EXECUTE FUNCTION impedir_alteracao_registro_auditavel();

DROP TRIGGER IF EXISTS ct_outbox_reprocessamentos_imutavel_truncate
    ON outbox_reprocessamentos;
CREATE TRIGGER ct_outbox_reprocessamentos_imutavel_truncate
BEFORE TRUNCATE ON outbox_reprocessamentos
FOR EACH STATEMENT EXECUTE FUNCTION impedir_alteracao_registro_auditavel();

COMMIT;
