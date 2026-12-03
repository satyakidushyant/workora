namespace Workora.Persistence.Migrations;

/// <summary>
/// Data backfill for the AddMultiTenancy migration (MultiTenancy_Architecture.md §9).
/// Runs after the tenant columns are added and before the tenant foreign keys and unique indexes are created.
/// <list type="number">
/// <item>Every existing company becomes the first company of its own new tenant (status Active).</item>
/// <item><c>employees.company_id</c> is taken from the employee's department, and users from their employee record.</item>
/// <item><c>tenant_id</c> is filled table by table from <c>company_id</c>/<c>employee_id</c>/<c>user_id</c> and from
/// single-column foreign keys to any parent that already has a tenant (company → branch → employee → leave request …), until nothing changes.</item>
/// <item>If the database has exactly one tenant, any row still without a tenant joins it.</item>
/// </list>
/// Platform rows (the SuperAdmin user, system roles, audit rows without a user) keep <c>tenant_id = NULL</c>.
/// </summary>
internal static class MultiTenancyBackfill
{
    public const string Sql = """
DO $backfill$
DECLARE
    fk RECORD;
    changed INTEGER;
    total_changed INTEGER;
    tenant_count INTEGER;
    single_tenant INTEGER;
    leftover INTEGER;
    tbl RECORD;
BEGIN
    -- 1. One tenant per existing company.
    INSERT INTO tenants (code, name, legal_name, primary_email, phone, country_code, time_zone, status,
                         uuid, is_active, created_at, is_deleted)
    SELECT left(c.code, 20),
           left(c.name, 200),
           left(c.name, 200),
           left(coalesce(nullif(c.email, ''), 'admin@' || lower(c.code) || '.invalid'), 256),
           left(c.phone, 20),
           'IN',
           'Asia/Kolkata',
           'Active',
           gen_random_uuid(),
           c.is_active,
           now(),
           false
    FROM companies c
    WHERE NOT EXISTS (SELECT 1 FROM tenants t WHERE t.code = left(c.code, 20));

    UPDATE companies c
    SET tenant_id = t.id
    FROM tenants t
    WHERE t.code = left(c.code, 20) AND c.tenant_id = 0;

    -- 2. Employees belong to the company of their department.
    UPDATE employees e
    SET company_id = d.company_id
    FROM departments d
    WHERE d.id = e.department_id AND e.company_id = 0;

    -- 3. Follow foreign keys to parents that already have a tenant, until nothing changes.
    LOOP
        total_changed := 0;

        -- Users point to nothing; their employee record points to them (employees.user_id).
        UPDATE users u
        SET tenant_id = e.tenant_id
        FROM employees e
        WHERE e.user_id = u.id AND u.tenant_id IS NULL AND e.tenant_id <> 0;
        GET DIAGNOSTICS changed = ROW_COUNT;
        total_changed := total_changed + changed;

        -- Well-known parent columns, also where no foreign key constraint exists.
        FOR fk IN
            SELECT c.table_name AS child_table,
                   c.column_name AS child_column,
                   CASE c.column_name WHEN 'company_id' THEN 'companies'
                                      WHEN 'employee_id' THEN 'employees'
                                      ELSE 'users' END AS parent_table,
                   'id' AS parent_column
            FROM information_schema.columns c
            JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name
            WHERE c.table_schema = current_schema()
              AND t.table_type = 'BASE TABLE'
              AND c.column_name IN ('company_id', 'employee_id', 'user_id')
              AND c.table_name NOT IN ('companies', 'employees', 'users')
              AND EXISTS (SELECT 1 FROM information_schema.columns x
                          WHERE x.table_schema = c.table_schema AND x.table_name = c.table_name AND x.column_name = 'tenant_id')
        LOOP
            EXECUTE format(
                'UPDATE %1$I AS ch SET tenant_id = pa.tenant_id FROM %3$I AS pa
                 WHERE ch.%2$I = pa.%4$I
                   AND coalesce(ch.tenant_id, 0) = 0
                   AND coalesce(pa.tenant_id, 0) <> 0',
                fk.child_table, fk.child_column, fk.parent_table, fk.parent_column);
            GET DIAGNOSTICS changed = ROW_COUNT;
            total_changed := total_changed + changed;
        END LOOP;

        FOR fk IN
            SELECT child.relname  AS child_table,
                   child_col.attname AS child_column,
                   parent.relname AS parent_table,
                   parent_col.attname AS parent_column
            FROM pg_constraint con
            JOIN pg_class child ON child.oid = con.conrelid
            JOIN pg_class parent ON parent.oid = con.confrelid
            JOIN pg_namespace ns ON ns.oid = child.relnamespace
            JOIN pg_attribute child_col ON child_col.attrelid = con.conrelid AND child_col.attnum = con.conkey[1]
            JOIN pg_attribute parent_col ON parent_col.attrelid = con.confrelid AND parent_col.attnum = con.confkey[1]
            WHERE con.contype = 'f'
              AND array_length(con.conkey, 1) = 1
              AND ns.nspname = current_schema()
              AND child.relname <> parent.relname
              AND EXISTS (SELECT 1 FROM information_schema.columns
                          WHERE table_schema = current_schema() AND table_name = child.relname AND column_name = 'tenant_id')
              AND EXISTS (SELECT 1 FROM information_schema.columns
                          WHERE table_schema = current_schema() AND table_name = parent.relname AND column_name = 'tenant_id')
        LOOP
            EXECUTE format(
                'UPDATE %1$I AS ch SET tenant_id = pa.tenant_id FROM %3$I AS pa
                 WHERE ch.%2$I = pa.%4$I
                   AND coalesce(ch.tenant_id, 0) = 0
                   AND coalesce(pa.tenant_id, 0) <> 0',
                fk.child_table, fk.child_column, fk.parent_table, fk.parent_column);
            GET DIAGNOSTICS changed = ROW_COUNT;
            total_changed := total_changed + changed;
        END LOOP;

        EXIT WHEN total_changed = 0;
    END LOOP;

    -- 4. Single-tenant databases: everything left over belongs to that tenant.
    SELECT count(*), min(id) INTO tenant_count, single_tenant FROM tenants;

    FOR tbl IN
        SELECT c.table_name, c.is_nullable
        FROM information_schema.columns c
        JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name
        WHERE c.table_schema = current_schema()
          AND c.column_name = 'tenant_id'
          AND t.table_type = 'BASE TABLE'
    LOOP
        IF tbl.is_nullable = 'NO' THEN
            IF tenant_count = 1 THEN
                EXECUTE format('UPDATE %I SET tenant_id = %s WHERE tenant_id = 0', tbl.table_name, single_tenant);
            END IF;

            EXECUTE format('SELECT count(*) FROM %I WHERE tenant_id = 0', tbl.table_name) INTO leftover;
            IF leftover > 0 THEN
                RAISE WARNING 'Multi-tenancy backfill: % row(s) in % have no tenant and will be hidden until fixed.',
                    leftover, tbl.table_name;
            END IF;
        END IF;
    END LOOP;

    -- 5. SuperAdmin is a platform role that tenants never see.
    UPDATE roles SET is_platform_role = true WHERE name = 'SuperAdmin';
END
$backfill$;
""";
}
