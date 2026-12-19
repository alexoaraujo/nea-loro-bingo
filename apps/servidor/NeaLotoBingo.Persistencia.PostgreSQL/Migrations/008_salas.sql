-- NEA Loto Bingo Online — salas e vínculo opcional de rodadas.
-- Aplicar exclusivamente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS salas (
    id UUID PRIMARY KEY,
    codigo VARCHAR(12) NOT NULL UNIQUE,
    nome VARCHAR(100) NOT NULL,
    descricao VARCHAR(500) NULL,
    tipo_acesso VARCHAR(10) NOT NULL
        CHECK (tipo_acesso IN ('PUBLICA', 'PRIVADA')),
    estado VARCHAR(10) NOT NULL DEFAULT 'ATIVA'
        CHECK (estado IN ('ATIVA', 'INATIVA')),
    capacidade_jogadores SMALLINT NOT NULL DEFAULT 90
        CHECK (capacidade_jogadores BETWEEN 1 AND 500),
    criada_por_sub VARCHAR(160) NOT NULL,
    criada_em_utc TIMESTAMPTZ NOT NULL,
    atualizada_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT ck_sala_codigo_nao_vazio CHECK (length(trim(codigo)) > 0),
    CONSTRAINT ck_sala_nome_nao_vazio CHECK (length(trim(nome)) > 0),
    CONSTRAINT ck_sala_criador_nao_vazio CHECK (length(trim(criada_por_sub)) > 0)
);

ALTER TABLE rodadas
    ADD COLUMN IF NOT EXISTS sala_id UUID NULL
    REFERENCES salas(id) ON DELETE RESTRICT;

CREATE INDEX IF NOT EXISTS ix_salas_estado_acesso_nome
    ON salas (estado, tipo_acesso, nome);

CREATE INDEX IF NOT EXISTS ix_rodadas_sala_criada
    ON rodadas (sala_id, criada_em_utc DESC)
    WHERE sala_id IS NOT NULL;

COMMIT;
