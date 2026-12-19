-- NEA Loto Bingo Online — auditoria de solicitações de marcação manual.
-- A marcação efetiva continua derivada das bolas persistidas; esta tabela registra
-- apenas solicitações validadas pelo servidor.

BEGIN;

CREATE TABLE IF NOT EXISTS solicitacoes_marcacao_manual (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL,
    cartela_id UUID NOT NULL,
    usuario_sub VARCHAR(160) NOT NULL,
    numero SMALLINT NOT NULL CHECK (numero BETWEEN 1 AND 90),
    resultado VARCHAR(10) NOT NULL CHECK (resultado IN ('ACEITA', 'REJEITADA')),
    motivo VARCHAR(80) NOT NULL,
    bola_id UUID NULL,
    sequencia_bola SMALLINT NULL CHECK (sequencia_bola BETWEEN 1 AND 90),
    chave_idempotencia VARCHAR(80) NOT NULL,
    criada_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_marcacao_manual_cartela
        FOREIGN KEY (rodada_id, cartela_id)
        REFERENCES cartelas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT fk_marcacao_manual_participante
        FOREIGN KEY (rodada_id, usuario_sub)
        REFERENCES participantes_rodada (rodada_id, usuario_sub)
        ON DELETE RESTRICT,
    CONSTRAINT fk_marcacao_manual_bola
        FOREIGN KEY (rodada_id, bola_id)
        REFERENCES bolas_sorteadas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT uq_marcacao_manual_idempotencia
        UNIQUE (rodada_id, usuario_sub, chave_idempotencia),
    CONSTRAINT ck_marcacao_manual_resultado CHECK (
        (resultado = 'ACEITA' AND bola_id IS NOT NULL AND sequencia_bola IS NOT NULL)
        OR
        (resultado = 'REJEITADA' AND bola_id IS NULL AND sequencia_bola IS NULL)
    )
);

CREATE INDEX IF NOT EXISTS ix_marcacao_manual_cartela_data
    ON solicitacoes_marcacao_manual (rodada_id, cartela_id, criada_em_utc DESC);

COMMIT;
