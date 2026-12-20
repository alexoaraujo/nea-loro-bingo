-- NEA Loto Bingo Online — configuração de premiações por rodada.
-- Migration aditiva e compatível: preserva rodadas, etapas e ganhadores existentes.
-- Aplicar exclusivamente no banco novo nea_loto_bingo; nunca em bases legadas.

BEGIN;

CREATE TABLE IF NOT EXISTS configuracoes_premiacao_rodada (
    rodada_id UUID PRIMARY KEY
        REFERENCES rodadas(id) ON DELETE RESTRICT,
    versao SMALLINT NOT NULL DEFAULT 1 CHECK (versao > 0),
    quadra_habilitada BOOLEAN NOT NULL DEFAULT FALSE,
    dupla_linha_habilitada BOOLEAN NOT NULL DEFAULT FALSE,
    bingo_consolacao_habilitado BOOLEAN NOT NULL DEFAULT FALSE,
    limite_acumulado_bolas SMALLINT NOT NULL DEFAULT 40
        CHECK (limite_acumulado_bolas BETWEEN 1 AND 90),
    configurada_por VARCHAR(120) NOT NULL DEFAULT 'sistema:configuracao-padrao',
    configurada_em_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    congelada_em_utc TIMESTAMPTZ NULL,
    CONSTRAINT ck_config_premiacao_ator CHECK (length(trim(configurada_por)) > 0)
);

-- Rodadas preexistentes recebem configuração padrão sem alterar etapas ou ganhadores.
INSERT INTO configuracoes_premiacao_rodada
    (rodada_id, versao, quadra_habilitada, dupla_linha_habilitada,
     bingo_consolacao_habilitado, limite_acumulado_bolas,
     configurada_por, configurada_em_utc)
SELECT r.id, 1, FALSE,
       EXISTS (
           SELECT 1 FROM etapas_premiacao_rodada e
            WHERE e.rodada_id = r.id AND e.etapa_codigo = 'DUAS_LINHAS'
       ),
       FALSE, 40, 'sistema:migracao-012', COALESCE(r.criada_em_utc, NOW())
  FROM rodadas r
ON CONFLICT (rodada_id) DO NOTHING;

-- Aumenta o catálogo de etapas sem reescrever os registros existentes.
ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS etapas_premiacao_rodada_etapa_codigo_check;
ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS ck_etapas_premiacao_codigo;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT ck_etapas_premiacao_codigo
    CHECK (etapa_codigo IN (
        'UMA_LINHA', 'DUAS_LINHAS', 'CARTELA_CHEIA',
        'QUADRA', 'BINGO_CONSOLACAO'
    ));

ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS etapas_premiacao_rodada_ordem_check;
ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS ck_etapas_premiacao_ordem;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT ck_etapas_premiacao_ordem
    CHECK (ordem BETWEEN 1 AND 5);

ALTER TABLE etapas_premiacao_rodada
    ALTER COLUMN estado TYPE VARCHAR(16);
ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS etapas_premiacao_rodada_estado_check;
ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS ck_etapas_premiacao_estado;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT ck_etapas_premiacao_estado
    CHECK (estado IN ('ABERTA', 'AGUARDANDO', 'ENCERRADA', 'SEM_GANHADOR'));

ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS ck_etapa_premiacao_fechamento;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT ck_etapa_premiacao_fechamento CHECK (
        (estado = 'ABERTA' AND bola_id IS NULL
            AND sequencia_bola IS NULL AND encerrada_em_utc IS NULL)
        OR
        (estado = 'AGUARDANDO' AND bola_id IS NOT NULL
            AND sequencia_bola IS NOT NULL AND encerrada_em_utc IS NULL)
        OR
        (estado IN ('ENCERRADA', 'SEM_GANHADOR') AND bola_id IS NOT NULL
            AND sequencia_bola IS NOT NULL AND encerrada_em_utc IS NOT NULL)
    );

CREATE INDEX IF NOT EXISTS ix_config_premiacao_congelamento
    ON configuracoes_premiacao_rodada (congelada_em_utc, rodada_id);

CREATE OR REPLACE FUNCTION proteger_configuracao_premiacao_rodada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        RAISE EXCEPTION 'A configuração de premiação da rodada não pode ser removida.'
            USING ERRCODE = '55000';
    END IF;

    IF EXISTS (
        SELECT 1 FROM bolas_sorteadas
         WHERE rodada_id = OLD.rodada_id
    ) AND (
        NEW.quadra_habilitada IS DISTINCT FROM OLD.quadra_habilitada
        OR NEW.dupla_linha_habilitada IS DISTINCT FROM OLD.dupla_linha_habilitada
        OR NEW.bingo_consolacao_habilitado IS DISTINCT FROM OLD.bingo_consolacao_habilitado
        OR NEW.limite_acumulado_bolas IS DISTINCT FROM OLD.limite_acumulado_bolas
        OR NEW.versao IS DISTINCT FROM OLD.versao
    ) THEN
        RAISE EXCEPTION 'A configuração de premiação está congelada após a primeira bola.'
            USING ERRCODE = '55000';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_proteger_configuracao_premiacao
    ON configuracoes_premiacao_rodada;
CREATE TRIGGER trg_proteger_configuracao_premiacao
BEFORE UPDATE OR DELETE ON configuracoes_premiacao_rodada
FOR EACH ROW EXECUTE FUNCTION proteger_configuracao_premiacao_rodada();

COMMIT;
