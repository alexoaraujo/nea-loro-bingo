-- NEA Loto Bingo Online — modelo de papéis e privilégios mínimos.
-- Executar após Migrations/*.sql; antes delas, executar 00_bootstrap_proprietario_neon.sql.
-- EXECUTAR SOMENTE após aprovação, no banco nea_loto_bingo, com papel administrativo.
-- Não define senhas. Criar/rotacionar credenciais pelo cofre/console do provedor.
-- O papel nea_loto_migrator deve executar SET ROLE nea_loto_schema_owner antes das migrations.

BEGIN;

DO $role_setup$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_schema_owner') THEN
        RAISE EXCEPTION 'Papel nea_loto_schema_owner ausente. Execute 00_bootstrap_proprietario_neon.sql antes das migrations.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_migrator') THEN
        CREATE ROLE nea_loto_migrator LOGIN NOINHERIT;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_runtime') THEN
        CREATE ROLE nea_loto_runtime LOGIN NOINHERIT;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_audit_reader') THEN
        CREATE ROLE nea_loto_audit_reader LOGIN NOINHERIT;
    END IF;
END;
$role_setup$;

-- Normaliza LOGIN/INHERIT mesmo quando os papéis já existiam como NOLOGIN.
-- Atributos administrativos são verificados, não alterados: o executor Neon
-- pode não ser SUPERUSER. Senhas são geridas fora deste script.
ALTER ROLE nea_loto_schema_owner NOLOGIN NOINHERIT;
ALTER ROLE nea_loto_migrator LOGIN NOINHERIT;
ALTER ROLE nea_loto_runtime LOGIN NOINHERIT;
ALTER ROLE nea_loto_audit_reader LOGIN NOINHERIT;

DO $role_guard$
BEGIN
    IF EXISTS (
        SELECT 1
          FROM pg_roles
         WHERE rolname IN (
             'nea_loto_schema_owner',
             'nea_loto_migrator',
             'nea_loto_runtime',
             'nea_loto_audit_reader'
         )
           AND (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
    ) THEN
        RAISE EXCEPTION 'Um papel NEA possui atributo administrativo proibido; correção exige administrador autorizado.';
    END IF;
END;
$role_guard$;

-- Um papel criado por um administrador CREATEROLE recebe ADMIN OPTION, mas
-- nasce com SET FALSE. Habilita SET ROLE para que o administrador possa
-- transferir o schema e conceder privilégios em objetos pertencentes ao owner.
-- Se o executor não tiver ADMIN OPTION sobre nea_loto_schema_owner, a execução falha
-- explicitamente em vez de prosseguir com privilégios incompletos.
GRANT nea_loto_schema_owner TO CURRENT_USER WITH INHERIT FALSE, SET TRUE;

-- O migrador só assume propriedade durante a janela controlada de migrations.
GRANT nea_loto_schema_owner TO nea_loto_migrator WITH INHERIT FALSE, SET TRUE;

-- A propriedade do schema e os privilégios dos objetos são administrados
-- assumindo explicitamente o papel proprietário. O administrador não precisa
-- herdar permanentemente os privilégios desse papel.
ALTER SCHEMA public OWNER TO nea_loto_schema_owner;
SET ROLE nea_loto_schema_owner;

REVOKE ALL ON SCHEMA public FROM PUBLIC;
REVOKE ALL ON SCHEMA public FROM nea_loto_runtime, nea_loto_audit_reader, nea_loto_migrator;
GRANT USAGE ON SCHEMA public TO nea_loto_migrator, nea_loto_runtime, nea_loto_audit_reader;

-- Remove privilégios implícitos de PUBLIC e aplica somente os direitos explicitados.
REVOKE ALL PRIVILEGES ON ALL TABLES IN SCHEMA public FROM PUBLIC;
REVOKE ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public FROM PUBLIC;
REVOKE ALL PRIVILEGES ON ALL FUNCTIONS IN SCHEMA public FROM PUBLIC;

-- Runtime: leitura e inclusão como padrão; nunca DELETE ou TRUNCATE.
GRANT SELECT, INSERT ON ALL TABLES IN SCHEMA public TO nea_loto_runtime;

-- Atualizações somente nas tabelas operacionais que exigem transição controlada.
GRANT UPDATE ON
    rodadas,
    outbox_mensagens,
    participantes_rodada,
    jogadores,
    etapas_premiacao_rodada,
    configuracoes_premiacao_rodada,
    salas,
    agendamentos_rodada
TO nea_loto_runtime;

-- Leitor de auditoria: somente SELECT.
GRANT SELECT ON ALL TABLES IN SCHEMA public TO nea_loto_audit_reader;

-- O ledger de migrations contém checksums e controle de execução; somente o proprietário
-- pode consultá-lo ou alterá-lo. A condição preserva compatibilidade com bootstrap anterior
-- no qual o ledger ainda não foi criado.
DO $ledger_privileges$
BEGIN
    IF to_regclass('public.nea_schema_migrations') IS NOT NULL THEN
        EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM PUBLIC';
        EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_runtime';
        EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_audit_reader';
        EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_migrator';
    END IF;
END;
$ledger_privileges$;

-- Nenhum papel de aplicação recebe privilégios de criação de objetos.
REVOKE CREATE ON SCHEMA public FROM nea_loto_runtime, nea_loto_audit_reader, nea_loto_migrator;

-- Novas tabelas criadas pelo proprietário recebem apenas direitos mínimos.
ALTER DEFAULT PRIVILEGES FOR ROLE nea_loto_schema_owner IN SCHEMA public
    REVOKE ALL ON TABLES FROM PUBLIC;
ALTER DEFAULT PRIVILEGES FOR ROLE nea_loto_schema_owner IN SCHEMA public
    GRANT SELECT, INSERT ON TABLES TO nea_loto_runtime;
ALTER DEFAULT PRIVILEGES FOR ROLE nea_loto_schema_owner IN SCHEMA public
    GRANT SELECT ON TABLES TO nea_loto_audit_reader;
ALTER DEFAULT PRIVILEGES FOR ROLE nea_loto_schema_owner IN SCHEMA public
    REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;

-- A função de validação é chamada pelo domínio e pode ser consultada pelo runtime.
GRANT EXECUTE ON FUNCTION validar_matriz_cartela_90(UUID) TO nea_loto_runtime;

RESET ROLE;

-- Privilégios do banco são concedidos pelo proprietário do banco, fora do SET ROLE
-- do proprietário do schema.
DO $database_grants$
BEGIN
    EXECUTE format(
        'REVOKE CONNECT, TEMPORARY ON DATABASE %I FROM PUBLIC',
        current_database()
    );
    EXECUTE format(
        'GRANT CONNECT ON DATABASE %I TO nea_loto_schema_owner, nea_loto_migrator, nea_loto_runtime, nea_loto_audit_reader',
        current_database()
    );
END;
$database_grants$;

COMMIT;
