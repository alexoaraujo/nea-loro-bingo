-- Agendamento pontual, auditável e recuperável de rodadas.
-- Migration aditiva; não altera nem remove dados existentes.
BEGIN;

CREATE TABLE IF NOT EXISTS agendamentos_rodada (
    id UUID PRIMARY KEY,
    rodada_id UUID NOT NULL UNIQUE REFERENCES rodadas(id) ON DELETE RESTRICT,
    programada_para_utc TIMESTAMPTZ NOT NULL,
    estado VARCHAR(24) NOT NULL DEFAULT 'AGENDADO'
        CHECK (estado IN ('AGENDADO','PROCESSANDO','EXECUTADO','CANCELADO','OBSOLETO','FALHA_REPROCESSAVEL')),
    criado_por_sub VARCHAR(160) NOT NULL,
    criado_em_utc TIMESTAMPTZ NOT NULL,
    atualizado_em_utc TIMESTAMPTZ NOT NULL,
    processado_em_utc TIMESTAMPTZ NULL,
    lease_ate_utc TIMESTAMPTZ NULL,
    lease_por VARCHAR(160) NULL,
    tentativas INTEGER NOT NULL DEFAULT 0 CHECK (tentativas >= 0),
    ultima_falha VARCHAR(2000) NULL,
    CONSTRAINT ck_agendamento_ator CHECK (length(trim(criado_por_sub)) > 0),
    CONSTRAINT ck_agendamento_lease CHECK (
        (estado = 'PROCESSANDO' AND lease_ate_utc IS NOT NULL AND lease_por IS NOT NULL)
        OR estado <> 'PROCESSANDO'
    )
);

CREATE INDEX IF NOT EXISTS ix_agendamentos_rodada_vencidos
    ON agendamentos_rodada (programada_para_utc, lease_ate_utc, criado_em_utc)
    WHERE estado IN ('AGENDADO','PROCESSANDO','FALHA_REPROCESSAVEL');

CREATE TABLE IF NOT EXISTS eventos_agendamento_rodada (
    id UUID PRIMARY KEY,
    agendamento_id UUID NOT NULL REFERENCES agendamentos_rodada(id) ON DELETE RESTRICT,
    tipo_evento VARCHAR(32) NOT NULL
        CHECK (tipo_evento IN ('CRIADO','REAGENDADO','CANCELADO','PROCESSAMENTO_INICIADO','EXECUTADO','OBSOLETO','FALHA')),
    ator_referencia VARCHAR(160) NOT NULL,
    programada_para_utc TIMESTAMPTZ NOT NULL,
    ocorrido_em_utc TIMESTAMPTZ NOT NULL,
    detalhes VARCHAR(2000) NULL
);

CREATE INDEX IF NOT EXISTS ix_eventos_agendamento_rodada
    ON eventos_agendamento_rodada (agendamento_id, ocorrido_em_utc, id);

CREATE OR REPLACE FUNCTION impedir_alteracao_evento_agendamento_rodada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'Eventos de agendamento são imutáveis.'
        USING ERRCODE = '55000';
END;
$$;

DROP TRIGGER IF EXISTS trg_eventos_agendamento_rodada_imutaveis
    ON eventos_agendamento_rodada;

CREATE TRIGGER trg_eventos_agendamento_rodada_imutaveis
    BEFORE UPDATE OR DELETE ON eventos_agendamento_rodada
    FOR EACH ROW EXECUTE FUNCTION impedir_alteracao_evento_agendamento_rodada();

COMMIT;
