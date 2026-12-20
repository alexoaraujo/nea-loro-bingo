-- NEA Loto Bingo Online — integridade entre rodada, idempotência e matriz de cartelas.
-- Migration aditiva: não remove nem reescreve registros existentes.
-- Aplicar somente após a 012 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

-- Pré-validação: não ocultar inconsistências preexistentes.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1
          FROM chaves_idempotencia c
          JOIN bolas_sorteadas b ON b.id = c.evento_id
         WHERE b.rodada_id <> c.rodada_id
    ) THEN
        RAISE EXCEPTION
            'Migration 013 bloqueada: há chaves de idempotência vinculadas a bolas de outra rodada. Corrigir e auditar os registros antes de prosseguir.'
            USING ERRCODE = '23514';
    END IF;
END;
$$;

-- A chave composta impede que uma chave de uma rodada aponte para evento de outra.
ALTER TABLE chaves_idempotencia
    DROP CONSTRAINT IF EXISTS fk_chave_idempotencia_evento_rodada;

ALTER TABLE chaves_idempotencia
    ADD CONSTRAINT fk_chave_idempotencia_evento_rodada
    FOREIGN KEY (rodada_id, evento_id)
    REFERENCES bolas_sorteadas (rodada_id, id)
    ON DELETE RESTRICT;

-- Revalida tanto a matriz de origem quanto a de destino quando uma posição
-- é movida entre cartelas. Também cobre alteração do identificador da cartela.
CREATE OR REPLACE FUNCTION validar_cartela_90_adiada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    identificador UUID;
BEGIN
    IF TG_TABLE_NAME = 'cartelas' THEN
        IF TG_OP = 'UPDATE' AND OLD.id IS DISTINCT FROM NEW.id THEN
            PERFORM validar_matriz_cartela_90(OLD.id);
        END IF;
        identificador := NEW.id;
    ELSIF TG_OP = 'DELETE' THEN
        identificador := OLD.cartela_id;
    ELSE
        IF TG_OP = 'UPDATE'
           AND OLD.cartela_id IS DISTINCT FROM NEW.cartela_id THEN
            PERFORM validar_matriz_cartela_90(OLD.cartela_id);
        END IF;
        identificador := NEW.cartela_id;
    END IF;

    PERFORM validar_matriz_cartela_90(identificador);
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS ct_cartela_90_completa ON cartelas;
CREATE CONSTRAINT TRIGGER ct_cartela_90_completa
AFTER INSERT OR UPDATE ON cartelas
DEFERRABLE INITIALLY DEFERRED
FOR EACH ROW EXECUTE FUNCTION validar_cartela_90_adiada();

DROP TRIGGER IF EXISTS ct_cartela_90_posicoes ON cartela_numeros;
CREATE CONSTRAINT TRIGGER ct_cartela_90_posicoes
AFTER INSERT OR UPDATE OR DELETE ON cartela_numeros
DEFERRABLE INITIALLY DEFERRED
FOR EACH ROW EXECUTE FUNCTION validar_cartela_90_adiada();

COMMIT;
