-- NEA Loto Bingo Online — proteção de registros auditáveis contra alteração e exclusão.
-- Migration aditiva: não altera dados existentes.
-- Aplicar somente após a 015 e exclusivamente no banco novo nea_loto_bingo.

BEGIN;

CREATE OR REPLACE FUNCTION impedir_alteracao_registro_auditavel()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION
        'O registro da tabela % é imutável; a operação % não é permitida.',
        TG_TABLE_NAME, TG_OP
        USING ERRCODE = '55000';
END;
$$;

-- Registros que representam fatos já ocorridos: somente INSERT e SELECT.
DO $$
DECLARE
    tabela TEXT;
    tabelas TEXT[] := ARRAY[
        'bolas_sorteadas',
        'chaves_idempotencia',
        'eventos_rodada',
        'eventos_sala',
        'ganhadores',
        'solicitacoes_marcacao_manual',
        'reivindicacoes_ganhador',
        'cartela_numeros'
    ];
BEGIN
    FOREACH tabela IN ARRAY tabelas LOOP
        EXECUTE format(
            'DROP TRIGGER IF EXISTS %I ON %I',
            'ct_' || tabela || '_imutavel_linhas', tabela
        );
        EXECUTE format(
            'CREATE TRIGGER %I
             BEFORE UPDATE OR DELETE ON %I
             FOR EACH ROW EXECUTE FUNCTION impedir_alteracao_registro_auditavel()',
            'ct_' || tabela || '_imutavel_linhas', tabela
        );

        EXECUTE format(
            'DROP TRIGGER IF EXISTS %I ON %I',
            'ct_' || tabela || '_imutavel_truncate', tabela
        );
        EXECUTE format(
            'CREATE TRIGGER %I
             BEFORE TRUNCATE ON %I
             FOR EACH STATEMENT EXECUTE FUNCTION impedir_alteracao_registro_auditavel()',
            'ct_' || tabela || '_imutavel_truncate', tabela
        );
    END LOOP;
END;
$$;

CREATE OR REPLACE FUNCTION proteger_etapa_premiacao_encerrada()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        RAISE EXCEPTION
            'Etapas de premiação não podem ser excluídas.'
            USING ERRCODE = '55000';
    END IF;

    IF OLD.estado = 'ENCERRADA' THEN
        RAISE EXCEPTION
            'Etapa de premiação encerrada é imutável.'
            USING ERRCODE = '55000';
    END IF;

    IF NEW.rodada_id IS DISTINCT FROM OLD.rodada_id
       OR NEW.etapa_codigo IS DISTINCT FROM OLD.etapa_codigo
       OR NEW.ordem IS DISTINCT FROM OLD.ordem THEN
        RAISE EXCEPTION
            'A identidade e a ordem da etapa de premiação são imutáveis.'
            USING ERRCODE = '55000';
    END IF;

    IF NEW.estado <> 'ENCERRADA' THEN
        RAISE EXCEPTION
            'A única transição persistente permitida para uma etapa é ABERTA para ENCERRADA.'
            USING ERRCODE = '55000';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS ct_etapa_premiacao_protegida ON etapas_premiacao_rodada;
CREATE TRIGGER ct_etapa_premiacao_protegida
BEFORE UPDATE OR DELETE ON etapas_premiacao_rodada
FOR EACH ROW EXECUTE FUNCTION proteger_etapa_premiacao_encerrada();

COMMIT;
