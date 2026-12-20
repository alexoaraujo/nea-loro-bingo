-- NEA Loto Bingo Online — resultado auditável do Acumulado/Top Bola.
-- Registra elegibilidade, não valor financeiro nem pagamento.
-- Aplicar exclusivamente no banco novo nea_loto_bingo.

BEGIN;

CREATE TABLE IF NOT EXISTS resultados_acumulado_rodada (
    rodada_id UUID PRIMARY KEY
        REFERENCES rodadas(id) ON DELETE RESTRICT,
    resultado_codigo VARCHAR(16) NOT NULL
        CHECK (resultado_codigo IN ('ELEGIVEL', 'PRESERVADO', 'SEM_BINGO')),
    bola_id UUID NOT NULL,
    sequencia_bola SMALLINT NOT NULL CHECK (sequencia_bola BETWEEN 1 AND 90),
    limite_bolas SMALLINT NOT NULL CHECK (limite_bolas BETWEEN 1 AND 90),
    cartelas_vencedoras INTEGER NOT NULL CHECK (cartelas_vencedoras >= 0),
    jogadores_distintos INTEGER NOT NULL CHECK (jogadores_distintos >= 0),
    registrado_em_utc TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_resultado_acumulado_bola
        FOREIGN KEY (rodada_id, bola_id, sequencia_bola)
        REFERENCES bolas_sorteadas (rodada_id, id, sequencia),
    CONSTRAINT ck_resultado_acumulado_consistencia CHECK (
        (resultado_codigo = 'ELEGIVEL'
            AND sequencia_bola <= limite_bolas
            AND cartelas_vencedoras > 0
            AND jogadores_distintos > 0
            AND jogadores_distintos <= cartelas_vencedoras)
        OR
        (resultado_codigo = 'PRESERVADO'
            AND sequencia_bola > limite_bolas
            AND cartelas_vencedoras > 0
            AND jogadores_distintos > 0
            AND jogadores_distintos <= cartelas_vencedoras)
        OR
        (resultado_codigo = 'SEM_BINGO'
            AND sequencia_bola = 90
            AND cartelas_vencedoras = 0
            AND jogadores_distintos = 0)
    )
);

CREATE INDEX IF NOT EXISTS ix_resultado_acumulado_codigo
    ON resultados_acumulado_rodada (resultado_codigo, registrado_em_utc);

-- Backfill somente de resultados que podem ser reconstruídos dos ganhadores
-- persistidos. Nenhum saldo ou valor financeiro é inferido.
WITH primeiro_corte AS (
    SELECT DISTINCT ON (rodada_id)
           rodada_id, bola_id, sequencia_bola
      FROM ganhadores
     WHERE etapa_codigo = 'CARTELA_CHEIA'
     ORDER BY rodada_id, sequencia_bola, cartela_id
),
ganhadores_corte AS (
    SELECT g.*
      FROM ganhadores g
      JOIN primeiro_corte p
        ON p.rodada_id = g.rodada_id
       AND p.bola_id = g.bola_id
       AND p.sequencia_bola = g.sequencia_bola
     WHERE g.etapa_codigo = 'CARTELA_CHEIA'
)
INSERT INTO resultados_acumulado_rodada
    (rodada_id, resultado_codigo, bola_id, sequencia_bola, limite_bolas,
     cartelas_vencedoras, jogadores_distintos, registrado_em_utc)
SELECT p.rodada_id,
       CASE WHEN p.sequencia_bola <= c.limite_acumulado_bolas
            THEN 'ELEGIVEL' ELSE 'PRESERVADO' END,
       p.bola_id,
       p.sequencia_bola,
       c.limite_acumulado_bolas,
       COUNT(g.cartela_id)::INTEGER,
       COUNT(DISTINCT g.usuario_sub)::INTEGER,
       MAX(g.validado_em_utc)
  FROM primeiro_corte p
  JOIN ganhadores_corte g ON g.rodada_id = p.rodada_id
  JOIN configuracoes_premiacao_rodada c ON c.rodada_id = p.rodada_id
 GROUP BY p.rodada_id, p.bola_id, p.sequencia_bola, c.limite_acumulado_bolas
ON CONFLICT (rodada_id) DO NOTHING;

-- Rodadas concluídas no limite de 90 bolas sem Bingo principal.
INSERT INTO resultados_acumulado_rodada
    (rodada_id, resultado_codigo, bola_id, sequencia_bola, limite_bolas,
     cartelas_vencedoras, jogadores_distintos, registrado_em_utc)
SELECT r.id, 'SEM_BINGO', b.id, b.sequencia,
       c.limite_acumulado_bolas, 0, 0, COALESCE(r.atualizada_em_utc, NOW())
  FROM rodadas r
  JOIN configuracoes_premiacao_rodada c ON c.rodada_id = r.id
  JOIN bolas_sorteadas b ON b.rodada_id = r.id AND b.sequencia = 90
 WHERE r.estado = 'CONCLUIDA'
   AND NOT EXISTS (
       SELECT 1 FROM ganhadores g
        WHERE g.rodada_id = r.id AND g.etapa_codigo = 'CARTELA_CHEIA'
   )
ON CONFLICT (rodada_id) DO NOTHING;

CREATE OR REPLACE FUNCTION proteger_resultado_acumulado_rodada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'Resultado do Acumulado é imutável; correções exigem evento compensatório.'
        USING ERRCODE = '55000';
END;
$$;

DROP TRIGGER IF EXISTS trg_proteger_resultado_acumulado
    ON resultados_acumulado_rodada;
CREATE TRIGGER trg_proteger_resultado_acumulado
BEFORE UPDATE OR DELETE ON resultados_acumulado_rodada
FOR EACH ROW EXECUTE FUNCTION proteger_resultado_acumulado_rodada();

COMMIT;
