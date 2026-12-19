-- NEA Loto Bingo Online — participação autorizada em rodadas.
-- Aplicar somente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS participantes_rodada (
    rodada_id UUID NOT NULL REFERENCES rodadas(id) ON DELETE RESTRICT,
    usuario_sub VARCHAR(160) NOT NULL,
    associado_por VARCHAR(160) NOT NULL,
    associado_em_utc TIMESTAMPTZ NOT NULL,
    revogado_por VARCHAR(160) NULL,
    revogado_em_utc TIMESTAMPTZ NULL,
    PRIMARY KEY (rodada_id, usuario_sub),
    CONSTRAINT ck_participante_sub_nao_vazio CHECK (length(trim(usuario_sub)) > 0),
    CONSTRAINT ck_associador_nao_vazio CHECK (length(trim(associado_por)) > 0),
    CONSTRAINT ck_revogacao_consistente CHECK (
        (revogado_em_utc IS NULL AND revogado_por IS NULL)
        OR (revogado_em_utc IS NOT NULL AND revogado_por IS NOT NULL)
    )
);

CREATE INDEX IF NOT EXISTS ix_participantes_rodada_usuario_ativos
    ON participantes_rodada (usuario_sub, rodada_id)
    WHERE revogado_em_utc IS NULL;

COMMIT;
