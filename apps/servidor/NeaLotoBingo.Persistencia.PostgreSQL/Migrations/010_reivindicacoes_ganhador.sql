-- NEA Loto Bingo Online — auditoria de reivindicações de ganhador.
-- A reivindicação não cria ganhador: apenas confirma resultado já validado pelo motor.

BEGIN;

CREATE TABLE IF NOT EXISTS reivindicacoes_ganhador (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL,
    cartela_id UUID NOT NULL,
    usuario_sub VARCHAR(160) NOT NULL,
    etapa_codigo VARCHAR(24) NOT NULL
        CHECK (etapa_codigo IN ('UMA_LINHA', 'DUAS_LINHAS', 'CARTELA_CHEIA')),
    resultado VARCHAR(12) NOT NULL
        CHECK (resultado IN ('CONFIRMADA', 'REJEITADA')),
    motivo VARCHAR(80) NOT NULL,
    sequencia_bola SMALLINT NULL CHECK (sequencia_bola BETWEEN 1 AND 90),
    chave_idempotencia VARCHAR(80) NOT NULL,
    criada_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_reivindicacao_cartela
        FOREIGN KEY (rodada_id, cartela_id)
        REFERENCES cartelas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT fk_reivindicacao_participante
        FOREIGN KEY (rodada_id, usuario_sub)
        REFERENCES participantes_rodada (rodada_id, usuario_sub)
        ON DELETE RESTRICT,
    CONSTRAINT uq_reivindicacao_idempotencia
        UNIQUE (rodada_id, usuario_sub, chave_idempotencia),
    CONSTRAINT ck_reivindicacao_resultado CHECK (
        (resultado = 'CONFIRMADA' AND sequencia_bola IS NOT NULL)
        OR
        (resultado = 'REJEITADA' AND sequencia_bola IS NULL)
    )
);

CREATE INDEX IF NOT EXISTS ix_reivindicacoes_ganhador_cartela
    ON reivindicacoes_ganhador (rodada_id, cartela_id, criada_em_utc DESC);

COMMIT;
