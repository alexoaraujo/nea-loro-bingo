-- NEA Loto Bingo Online — vínculo obrigatório entre jogador e sua cartela.
-- Migration aditiva e conservadora: preserva dados e bloqueia inconsistências preexistentes.
-- Aplicar somente após a 013 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
          FROM solicitacoes_marcacao_manual m
          JOIN cartelas c ON c.rodada_id = m.rodada_id AND c.id = m.cartela_id
         WHERE c.usuario_sub <> m.usuario_sub
    ) OR EXISTS (
        SELECT 1
          FROM ganhadores g
          JOIN cartelas c ON c.rodada_id = g.rodada_id AND c.id = g.cartela_id
         WHERE c.usuario_sub <> g.usuario_sub
    ) OR EXISTS (
        SELECT 1
          FROM reivindicacoes_ganhador r
          JOIN cartelas c ON c.rodada_id = r.rodada_id AND c.id = r.cartela_id
         WHERE c.usuario_sub <> r.usuario_sub
    ) THEN
        RAISE EXCEPTION
            'Migration 014 bloqueada: há registros que associam jogador diferente do proprietário da cartela. Auditar e corrigir antes de prosseguir.'
            USING ERRCODE = '23514';
    END IF;
END;
$$;

CREATE UNIQUE INDEX IF NOT EXISTS uq_cartelas_rodada_usuario_id
    ON cartelas (rodada_id, usuario_sub, id);

ALTER TABLE solicitacoes_marcacao_manual
    DROP CONSTRAINT IF EXISTS fk_marcacao_manual_cartela_jogador;
ALTER TABLE solicitacoes_marcacao_manual
    ADD CONSTRAINT fk_marcacao_manual_cartela_jogador
    FOREIGN KEY (rodada_id, usuario_sub, cartela_id)
    REFERENCES cartelas (rodada_id, usuario_sub, id)
    ON DELETE RESTRICT;

ALTER TABLE ganhadores
    DROP CONSTRAINT IF EXISTS fk_ganhador_cartela_jogador;
ALTER TABLE ganhadores
    ADD CONSTRAINT fk_ganhador_cartela_jogador
    FOREIGN KEY (rodada_id, usuario_sub, cartela_id)
    REFERENCES cartelas (rodada_id, usuario_sub, id)
    ON DELETE RESTRICT;

ALTER TABLE reivindicacoes_ganhador
    DROP CONSTRAINT IF EXISTS fk_reivindicacao_cartela_jogador;
ALTER TABLE reivindicacoes_ganhador
    ADD CONSTRAINT fk_reivindicacao_cartela_jogador
    FOREIGN KEY (rodada_id, usuario_sub, cartela_id)
    REFERENCES cartelas (rodada_id, usuario_sub, id)
    ON DELETE RESTRICT;

ALTER TABLE eventos_rodada
    DROP CONSTRAINT IF EXISTS ck_evento_rodada_estado_anterior;
ALTER TABLE eventos_rodada
    ADD CONSTRAINT ck_evento_rodada_estado_anterior
    CHECK (
        estado_anterior IS NULL
        OR estado_anterior IN ('RASCUNHO', 'PRONTA', 'ABERTA', 'PAUSADA',
                               'SORTEANDO', 'FINALIZANDO', 'CONCLUIDA', 'CANCELADA')
    );

ALTER TABLE eventos_rodada
    DROP CONSTRAINT IF EXISTS ck_evento_rodada_estado_novo;
ALTER TABLE eventos_rodada
    ADD CONSTRAINT ck_evento_rodada_estado_novo
    CHECK (
        estado_novo IN ('RASCUNHO', 'PRONTA', 'ABERTA', 'PAUSADA',
                        'SORTEANDO', 'FINALIZANDO', 'CONCLUIDA', 'CANCELADA')
    );

ALTER TABLE etapas_premiacao_rodada
    DROP CONSTRAINT IF EXISTS ck_etapa_premiacao_codigo_ordem;
ALTER TABLE etapas_premiacao_rodada
    ADD CONSTRAINT ck_etapa_premiacao_codigo_ordem
    CHECK (
        (etapa_codigo = 'UMA_LINHA' AND ordem = 1)
        OR (etapa_codigo = 'DUAS_LINHAS' AND ordem = 2)
        OR (etapa_codigo = 'CARTELA_CHEIA' AND ordem = 3)
    );

COMMIT;
