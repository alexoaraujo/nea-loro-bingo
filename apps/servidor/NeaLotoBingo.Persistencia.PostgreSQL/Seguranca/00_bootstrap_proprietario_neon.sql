-- NEA Loto Bingo Online — bootstrap mínimo do papel proprietário.
-- Executar no banco de destino, como proprietário do banco com CREATEROLE.
-- O executor precisa criar nea_loto_schema_owner ou possuir ADMIN OPTION sobre ele.
-- Não define senhas e não cria papéis de aplicação.
-- Após este script, aplicar Migrations/*.sql usando a sessão administrativa
-- com SET ROLE nea_loto_schema_owner. Depois executar 01_papeis_e_grants_neon.sql.

BEGIN;

DO $bootstrap_owner$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_schema_owner'
    ) THEN
        CREATE ROLE nea_loto_schema_owner NOLOGIN;
    END IF;
END;
$bootstrap_owner$;

-- A associação automática criada por CREATEROLE nasce com SET FALSE.
-- Concede uma associação explícita com SET TRUE, sem herança permanente.
GRANT nea_loto_schema_owner TO CURRENT_USER WITH INHERIT FALSE, SET TRUE;

-- O executor precisa ser dono do schema ou ter autorização equivalente.
ALTER SCHEMA public OWNER TO nea_loto_schema_owner;

-- Migrações futuras serão executadas assumindo o papel proprietário.
SET ROLE nea_loto_schema_owner;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
RESET ROLE;

COMMIT;
