-- NEA Loto Bingo Online — etapas tradicionais e ganhadores simultâneos.
-- Aplicar exclusivamente no banco novo nea_loto_bingo.
-- A apuração será persistida na mesma transação da bola sorteada.

BEGIN;

DO $
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
         WHERE conname = 'uq_bolas_sorteadas_rodada_id'
           AND conrelid = 'bolas_sorteadas'::regclass
    ) THEN
        ALTER TABLE bolas_sorteadas
            ADD CONSTRAINT uq_bolas_sorteadas_rodada_id UNIQUE (rodada_id, id);
    END IF;
END;
$;

CREATE TABLE IF NOT EXISTS etapas_premiacao_rodada (
    rodada_id UUID NOT NULL REFERENCES rodadas(id) ON DELETE RESTRICT,
    etapa_codigo VARCHAR(24) NOT NULL
        CHECK (etapa_codigo IN ('UMA_LINHA', 'DUAS_LINHAS', 'CARTELA_CHEIA')),
    ordem SMALLINT NOT NULL CHECK (ordem BETWEEN 1 AND 3),
    estado VARCHAR(12) NOT NULL DEFAULT 'ABERTA'
        CHECK (estado IN ('ABERTA', 'ENCERRADA')),
    bola_id UUID NULL,
    sequencia_bola SMALLINT NULL CHECK (sequencia_bola BETWEEN 1 AND 90),
    encerrada_em_utc TIMESTAMPTZ NULL,
    PRIMARY KEY (rodada_id, etapa_codigo),
    CONSTRAINT uq_etapa_premiacao_ordem UNIQUE (rodada_id, ordem),
    CONSTRAINT fk_etapa_bola_rodada
        FOREIGN KEY (rodada_id, bola_id)
        REFERENCES bolas_sorteadas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT ck_etapa_premiacao_fechamento CHECK (
        (estado = 'ABERTA' AND bola_id IS NULL AND sequencia_bola IS NULL AND encerrada_em_utc IS NULL)
        OR
        (estado = 'ENCERRADA' AND bola_id IS NOT NULL AND sequencia_bola IS NOT NULL AND encerrada_em_utc IS NOT NULL)
    )
);

CREATE TABLE IF NOT EXISTS ganhadores (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL,
    etapa_codigo VARCHAR(24) NOT NULL,
    cartela_id UUID NOT NULL,
    usuario_sub VARCHAR(160) NOT NULL,
    bola_id UUID NOT NULL,
    sequencia_bola SMALLINT NOT NULL CHECK (sequencia_bola BETWEEN 1 AND 90),
    validado_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_ganhador_etapa
        FOREIGN KEY (rodada_id, etapa_codigo)
        REFERENCES etapas_premiacao_rodada (rodada_id, etapa_codigo)
        ON DELETE RESTRICT,
    CONSTRAINT fk_ganhador_cartela
        FOREIGN KEY (rodada_id, cartela_id)
        REFERENCES cartelas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT fk_ganhador_participante
        FOREIGN KEY (rodada_id, usuario_sub)
        REFERENCES participantes_rodada (rodada_id, usuario_sub)
        ON DELETE RESTRICT,
    CONSTRAINT fk_ganhador_bola
        FOREIGN KEY (rodada_id, bola_id)
        REFERENCES bolas_sorteadas (rodada_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT uq_ganhador_cartela_etapa UNIQUE (rodada_id, etapa_codigo, cartela_id)
);

CREATE INDEX IF NOT EXISTS ix_ganhadores_jogador_historico
    ON ganhadores (usuario_sub, validado_em_utc DESC);

CREATE INDEX IF NOT EXISTS ix_etapas_premiacao_estado
    ON etapas_premiacao_rodada (rodada_id, estado, ordem);

COMMIT;
