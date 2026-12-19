-- NEA Loto Bingo Online — migração inicial do núcleo de sorteio.
-- Aplicar somente no banco novo nea_loto_bingo. Nunca executar contra bases legadas.
-- O registro inicial da rodada é criado pelo serviço de aplicação em etapa posterior.

BEGIN;

CREATE TABLE IF NOT EXISTS rodadas (
    id UUID PRIMARY KEY,
    estado VARCHAR(16) NOT NULL
        CHECK (estado IN ('RASCUNHO', 'PRONTA', 'ABERTA', 'PAUSADA',
                          'SORTEANDO', 'FINALIZANDO', 'CONCLUIDA', 'CANCELADA')),
    criada_em_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    atualizada_em_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS bolas_sorteadas (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL REFERENCES rodadas(id) ON DELETE RESTRICT,
    sequencia SMALLINT NOT NULL CHECK (sequencia BETWEEN 1 AND 90),
    numero SMALLINT NOT NULL CHECK (numero BETWEEN 1 AND 90),
    ocorrido_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT uq_bolas_sorteadas_rodada_sequencia UNIQUE (rodada_id, sequencia),
    CONSTRAINT uq_bolas_sorteadas_rodada_numero UNIQUE (rodada_id, numero)
);

CREATE TABLE IF NOT EXISTS chaves_idempotencia (
    rodada_id UUID NOT NULL REFERENCES rodadas(id) ON DELETE RESTRICT,
    chave VARCHAR(128) NOT NULL,
    evento_id UUID NOT NULL UNIQUE REFERENCES bolas_sorteadas(id) ON DELETE RESTRICT,
    criada_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_chaves_idempotencia PRIMARY KEY (rodada_id, chave)
);

CREATE INDEX IF NOT EXISTS ix_bolas_sorteadas_rodada_ocorrido
    ON bolas_sorteadas (rodada_id, ocorrido_em_utc);

COMMIT;
