-- Rol con el que la API se conecta: lee y escribe datos, pero no cambia el esquema ni administra la base.
-- Es idempotente: crea el rol o actualiza su clave y sus permisos. Se ejecuta como dueño de la base, en cada
-- migración y al restaurar una copia. Toma el nombre y la clave de APP_DB_USER y APP_DB_PASSWORD.
\set ON_ERROR_STOP 1
\getenv app_user APP_DB_USER
\getenv app_password APP_DB_PASSWORD

-- Con el mismo nombre que el dueño, las sentencias siguientes le quitarían sus privilegios.
SELECT :'app_user' = current_user AS is_owner, :'app_password' = '' AS no_password, current_database() AS db
\gset
\if :is_owner
    DO $$ BEGIN RAISE EXCEPTION 'POSTGRES_APP_USER debe ser distinto de POSTGRES_USER'; END $$;
\endif
\if :no_password
    DO $$ BEGIN RAISE EXCEPTION 'Falta POSTGRES_APP_PASSWORD'; END $$;
\endif

BEGIN;

SELECT format('CREATE ROLE %I', :'app_user')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = :'app_user')
\gexec

ALTER ROLE :"app_user" WITH
    LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS
    PASSWORD :'app_password';

-- Ni conexiones ni tablas temporales para cualquier otro rol.
REVOKE ALL ON DATABASE :"db" FROM PUBLIC;
GRANT CONNECT ON DATABASE :"db" TO :"app_user";

REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO :"app_user";
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO :"app_user";
GRANT USAGE ON ALL SEQUENCES IN SCHEMA public TO :"app_user";

-- El historial de migraciones es solo del dueño: la API no lo consulta.
REVOKE ALL ON TABLE public."__EFMigrationsHistory" FROM :"app_user";

COMMIT;
