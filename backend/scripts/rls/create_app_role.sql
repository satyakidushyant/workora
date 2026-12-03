-- Workora: application role for PostgreSQL row-level security (MultiTenancy_Architecture.md §5.5).
--
-- RLS policies (migration AddTenantHardening) do not bind the role that owns the tables. To enforce them, run the
-- API as a separate role that can read and write data but owns nothing, and keep the owner for migrations:
--
--   ConnectionStrings:DefaultConnection   -> this role (workora_app)
--   ConnectionStrings:MigrationConnection -> the owner (applies migrations at startup)
--   Database:EnableRowLevelSecurity       -> true (sets app.tenant_id / app.bypass_rls per connection)
--
-- Run as the table owner, connected to the Workora database:
--   psql -d <database> -v app_role=workora_app -v app_password='<secret>' -f create_app_role.sql
-- Re-run after a migration adds tables only if default privileges were not inherited (they are, see below).

SELECT format('CREATE ROLE %I LOGIN PASSWORD %L NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE', :'app_role', :'app_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'app_role') \gexec

SELECT format('GRANT CONNECT ON DATABASE %I TO %I', current_database(), :'app_role') \gexec
GRANT USAGE ON SCHEMA public TO :"app_role";
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO :"app_role";
GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA public TO :"app_role";

-- Tables and sequences created later by the owner (new migrations) get the same grants.
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO :"app_role";
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO :"app_role";

-- The migrations history is read at startup only through MigrationConnection; the app role does not need it.
REVOKE ALL ON TABLE "__EFMigrationsHistory" FROM :"app_role";
