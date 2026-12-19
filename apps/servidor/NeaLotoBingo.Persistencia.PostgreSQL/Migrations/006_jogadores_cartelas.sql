-- NEA Loto Bingo Online — jogadores e cartelas 3x5 (15 posições).
-- Política inicial: cartela vinculada a um participante ativo da rodada.
-- Não representa geometria tradicional de dezenas/colunas; ver pendências funcionais.
-- Aplicar exclusivamente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS jogadores (
    usuario_sub VARCHAR(160) PRIMARY KEY,
    nome_exibicao VARCHAR(100) NOT NULL,
    criado_em_utc TIMESTAMPTZ NOT NULL,
    atualizado_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT ck_jogador_sub_nao_vazio CHECK (length(trim(usuario_sub)) > 0),
    CONSTRAINT ck_jogador_nome_nao_vazio CHECK (length(trim(nome_exibicao)) > 0)
);

CREATE TABLE IF NOT EXISTS cartelas (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL,
    usuario_sub VARCHAR(160) NOT NULL,
    ordem SMALLINT NOT NULL CHECK (ordem > 0),
    estado VARCHAR(16) NOT NULL DEFAULT 'ATIVA'
        CHECK (estado IN ('ATIVA', 'CANCELADA')),
    criada_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_cartela_participante
        FOREIGN KEY (rodada_id, usuario_sub)
        REFERENCES participantes_rodada (rodada_id, usuario_sub)
        ON DELETE RESTRICT,
    CONSTRAINT uq_cartela_ordem_jogador UNIQUE (rodada_id, usuario_sub, ordem),
    CONSTRAINT uq_cartela_rodada_id UNIQUE (rodada_id, id)
);

CREATE TABLE IF NOT EXISTS cartela_numeros (
    cartela_id UUID NOT NULL REFERENCES cartelas(id) ON DELETE RESTRICT,
    posicao SMALLINT NOT NULL CHECK (posicao BETWEEN 0 AND 14),
    numero SMALLINT NOT NULL CHECK (numero BETWEEN 1 AND 90),
    PRIMARY KEY (cartela_id, posicao),
    CONSTRAINT uq_cartela_numero UNIQUE (cartela_id, numero)
);

CREATE INDEX IF NOT EXISTS ix_cartelas_rodada_jogador
    ON cartelas (rodada_id, usuario_sub, estado);

CREATE INDEX IF NOT EXISTS ix_cartela_numeros_numero
    ON cartela_numeros (numero, cartela_id);

COMMIT;
