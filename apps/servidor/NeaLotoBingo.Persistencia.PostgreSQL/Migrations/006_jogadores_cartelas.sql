-- NEA Loto Bingo Online — jogadores e cartelas LOTO 90.
-- A estrutura lógica é 3x9 (15 números); a apresentação 3x5 é uma projeção compacta.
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
    linha SMALLINT NOT NULL CHECK (linha BETWEEN 0 AND 2),
    coluna SMALLINT NOT NULL CHECK (coluna BETWEEN 0 AND 8),
    numero SMALLINT NOT NULL CHECK (numero BETWEEN 1 AND 90),
    PRIMARY KEY (cartela_id, posicao),
    CONSTRAINT uq_cartela_numero UNIQUE (cartela_id, numero),
    CONSTRAINT uq_cartela_coordenada UNIQUE (cartela_id, linha, coluna)
);

CREATE INDEX IF NOT EXISTS ix_cartelas_rodada_jogador
    ON cartelas (rodada_id, usuario_sub, estado);

CREATE INDEX IF NOT EXISTS ix_cartela_numeros_numero
    ON cartela_numeros (numero, cartela_id);

CREATE OR REPLACE FUNCTION validar_matriz_cartela_90(p_cartela_id UUID)
RETURNS VOID
LANGUAGE plpgsql
AS $$
DECLARE
    quantidade INTEGER;
BEGIN
    SELECT COUNT(*) INTO quantidade
      FROM cartela_numeros
     WHERE cartela_id = p_cartela_id;

    IF quantidade <> 15 THEN
        RAISE EXCEPTION 'Cartela % deve conter exatamente 15 números; encontrados %.',
            p_cartela_id, quantidade USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM cartela_numeros
         WHERE cartela_id = p_cartela_id
         GROUP BY linha
        HAVING COUNT(*) <> 5
    ) OR (SELECT COUNT(DISTINCT linha)
            FROM cartela_numeros
           WHERE cartela_id = p_cartela_id) <> 3 THEN
        RAISE EXCEPTION 'Cada uma das três linhas da cartela deve conter cinco números.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT g.coluna
          FROM generate_series(0, 8) AS g(coluna)
          LEFT JOIN cartela_numeros n
            ON n.cartela_id = p_cartela_id
           AND n.coluna = g.coluna
         GROUP BY g.coluna
        HAVING COUNT(n.numero) NOT BETWEEN 1 AND 3
    ) THEN
        RAISE EXCEPTION 'Cada coluna da cartela deve conter de um a três números.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM cartela_numeros
         WHERE cartela_id = p_cartela_id
           AND NOT (
               (coluna = 0 AND numero BETWEEN 1 AND 9)
               OR (coluna BETWEEN 1 AND 7 AND numero BETWEEN coluna * 10 AND coluna * 10 + 9)
               OR (coluna = 8 AND numero BETWEEN 80 AND 90)
           )
    ) THEN
        RAISE EXCEPTION 'Número fora da faixa tradicional da coluna da cartela.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM cartela_numeros superior
          JOIN cartela_numeros inferior
            ON inferior.cartela_id = superior.cartela_id
           AND inferior.coluna = superior.coluna
           AND inferior.linha > superior.linha
         WHERE superior.cartela_id = p_cartela_id
           AND superior.numero >= inferior.numero
    ) THEN
        RAISE EXCEPTION 'Os números de cada coluna devem crescer de cima para baixo.'
            USING ERRCODE = '23514';
    END IF;
END;
$$;

CREATE OR REPLACE FUNCTION validar_cartela_90_adiada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    identificador UUID;
BEGIN
    IF TG_TABLE_NAME = 'cartelas' THEN
        identificador := NEW.id;
    ELSIF TG_OP = 'DELETE' THEN
        identificador := OLD.cartela_id;
    ELSE
        identificador := NEW.cartela_id;
    END IF;

    PERFORM validar_matriz_cartela_90(identificador);
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS ct_cartela_90_completa ON cartelas;
CREATE CONSTRAINT TRIGGER ct_cartela_90_completa
AFTER INSERT ON cartelas
DEFERRABLE INITIALLY DEFERRED
FOR EACH ROW EXECUTE FUNCTION validar_cartela_90_adiada();

DROP TRIGGER IF EXISTS ct_cartela_90_posicoes ON cartela_numeros;
CREATE CONSTRAINT TRIGGER ct_cartela_90_posicoes
AFTER INSERT OR UPDATE OR DELETE ON cartela_numeros
DEFERRABLE INITIALLY DEFERRED
FOR EACH ROW EXECUTE FUNCTION validar_cartela_90_adiada();

COMMIT;
