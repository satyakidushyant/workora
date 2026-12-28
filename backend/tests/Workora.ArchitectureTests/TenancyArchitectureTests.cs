using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using FluentAssertions;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Persistence;
using Workora.Persistence.Security;
using Workora.Persistence.Services;

namespace Workora.ArchitectureTests;

/// <summary>
/// Tenancy rules that must hold for every entity, request, controller and query (MultiTenancy_Architecture.md §14.2).
/// </summary>
public class TenancyArchitectureTests
{
    /// <summary>Entities that are platform data and carry no tenant (§3.1).</summary>
    private static readonly HashSet<string> PlatformEntities = new(StringComparer.Ordinal)
    {
        "Permission", "PlanModule", "PlatformBroadcast", "PlatformSetting", "RolePermission", "SubscriptionPlan", "SupportHandoff", "Tenant", "UserRole"
    };

    /// <summary>Controllers that are not module-gated: sign-in, platform console, the organization itself and core administration.</summary>
    private static readonly HashSet<string> UngatedControllers = new(StringComparer.Ordinal)
    {
        "AuthController", "SuperAdminController", "PlatformUsersController", "SupportSessionsController", "TenantController", "AuditLogsController", "SystemSettingsController"
    };

    /// <summary>Source folders allowed to call <c>IgnoreQueryFilters</c>.</summary>
    private static readonly string[] IgnoreQueryFiltersAllowed =
    {
        "src/Workora.Persistence/",
        "src/Workora.Application/Features/SuperAdmin/",
        "src/Workora.Application/Features/Platform/"
    };

    private static readonly Lazy<IReadOnlyList<Type>> EntityTypes = new(() =>
    {
        using var db = CreateContext();
        return db.Model.GetEntityTypes()
            .Where(e => !e.IsOwned() && !e.HasSharedClrType)
            .Select(e => e.ClrType)
            .Distinct()
            .ToList();
    });

    [Fact]
    public void The_tests_see_the_whole_code_base()
    {
        EntityTypes.Value.Should().HaveCountGreaterThan(60);
        SourceFiles().Should().HaveCountGreaterThan(300);
        typeof(RequiresModuleAttribute).Assembly.GetTypes()
            .Count(t => typeof(ControllerBase).IsAssignableFrom(t)).Should().BeGreaterThan(30);
        SourceFiles().Count(f => File.ReadAllText(f.FullPath).Contains("IgnoreQueryFilters", StringComparison.Ordinal))
            .Should().BeGreaterThan(0, "the scan must find the known persistence usages");
    }

    [Fact]
    public void Every_entity_has_a_scope_marker_or_is_platform_data()
    {
        var unscoped = EntityTypes.Value
            .Where(t => !typeof(ITenantEntity).IsAssignableFrom(t) && !typeof(ITenantOptional).IsAssignableFrom(t))
            .Select(t => t.Name)
            .Where(name => !PlatformEntities.Contains(name))
            .ToList();

        unscoped.Should().BeEmpty("a new entity must implement ITenantEntity / ITenantOptional, or be added to the platform list in §3.1");
    }

    [Fact]
    public void Every_company_scoped_entity_is_also_a_tenant_entity()
    {
        var wrong = typeof(ITenantEntity).Assembly.GetTypes()
            .Where(t => typeof(ICompanyScoped).IsAssignableFrom(t) && !t.IsInterface && !typeof(ITenantEntity).IsAssignableFrom(t))
            .Select(t => t.Name)
            .ToList();

        wrong.Should().BeEmpty();
    }

    [Fact]
    public void Every_tenant_entity_maps_to_a_table_with_a_tenant_id_column()
    {
        using var db = CreateContext();
        var missing = db.Model.GetEntityTypes()
            .Where(e => typeof(ITenantEntity).IsAssignableFrom(e.ClrType) || typeof(ITenantOptional).IsAssignableFrom(e.ClrType))
            .Where(e => e.FindProperty(nameof(ITenantEntity.TenantId))?.GetColumnName() != "tenant_id")
            .Select(e => e.ClrType.Name)
            .ToList();

        missing.Should().BeEmpty("row-level security and purge both find tenant rows by the tenant_id column");
    }

    [Fact]
    public void Tenant_tables_can_be_purged_in_dependency_order()
    {
        using var db = CreateContext();
        var act = () => TenantTableCatalog.From(db.Model);

        var catalog = act.Should().NotThrow("required foreign keys between tables must not form a cycle").Subject;
        var position = catalog.Tables.Select((t, i) => (t.Name, i)).ToDictionary(x => x.Name, x => x.i);
        foreach (var table in catalog.Tables)
        {
            foreach (var fk in table.ForeignKeys.Where(fk => !fk.IsNullable && fk.PrincipalTable != table.Name))
            {
                position[table.Name].Should().BeLessThan(position[fk.PrincipalTable],
                    $"{table.Name} must be deleted before {fk.PrincipalTable}");
            }
        }
    }

    [Fact]
    public void No_request_accepts_a_tenant_id()
    {
        var offenders = typeof(ITenantContext).Assembly.GetTypes()
            .Where(t => t.GetInterfaces().Any(i => i == typeof(IBaseRequest)))
            .SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.Name == "TenantId")
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();

        offenders.Should().BeEmpty("the tenant comes from the token, never from the request (MT-I rule L1)");
    }

    [Fact]
    public void Tenant_controllers_are_module_gated()
    {
        var ungated = typeof(RequiresModuleAttribute).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .Where(t => t.GetCustomAttribute<RequiresModuleAttribute>() is null)
            .Select(t => t.Name)
            .Where(name => !UngatedControllers.Contains(name))
            .ToList();

        ungated.Should().BeEmpty("every tenant feature controller needs [RequiresModule] (§8.2)");
    }

    [Fact]
    public void Platform_routes_name_organizations_and_plans_by_uuid()
    {
        var intRoutes = typeof(RequiresModuleAttribute).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.Name.StartsWith("SuperAdmin", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods())
            .SelectMany(m => m.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Select(a => $"{m.Name}: {a.Template}"))
            .Where(route => route.Contains(":int}", StringComparison.Ordinal))
            .ToList();

        intRoutes.Should().BeEmpty("organizations and plans are named by uuid on the platform API, never by internal id (FR-02.12)");
    }

    [Fact]
    public void IgnoreQueryFilters_is_used_only_in_allowed_places()
    {
        var offenders = SourceFiles()
            .Where(f => File.ReadAllText(f.FullPath).Contains("IgnoreQueryFilters", StringComparison.Ordinal))
            .Where(f => !IgnoreQueryFiltersAllowed.Any(prefix => f.RelativePath.StartsWith(prefix, StringComparison.Ordinal)))
            .Select(f => f.RelativePath)
            .ToList();

        offenders.Should().BeEmpty("only persistence code and platform handlers may bypass the tenant filters (§5.2)");
    }

    [Fact]
    public void Entity_configurations_do_not_declare_unnamed_query_filters()
    {
        var offenders = SourceFiles()
            .Where(f => f.RelativePath.StartsWith("src/Workora.Persistence/Configurations/", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f.FullPath).Contains("HasQueryFilter(", StringComparison.Ordinal))
            .Select(f => f.RelativePath)
            .ToList();

        offenders.Should().BeEmpty("an unnamed filter would replace the SoftDelete / Tenant / Company convention filters");
    }

    [Fact]
    public void Cache_keys_written_by_code_are_platform_or_tenant_scoped_by_the_cache()
    {
        // A literal key passed straight to the cache must be a platform key; tenant keys are scoped by
        // TenantAwareCacheService, so code must not build its own "t:" prefix.
        var offenders = SourceFiles()
            .Where(f => File.ReadAllText(f.FullPath).Contains("\"t:", StringComparison.Ordinal))
            .Where(f => !f.RelativePath.EndsWith("TenantAwareCacheService.cs", StringComparison.Ordinal) &&
                        !f.RelativePath.EndsWith("RateLimitPartitions.cs", StringComparison.Ordinal))
            .Select(f => f.RelativePath)
            .ToList();

        offenders.Should().BeEmpty();
    }

    /// <summary>A context for reading the model and the SQL of queries; it never connects.</summary>
    internal static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=model_only")
            .UseSnakeCaseNamingConvention();
        options.UseFieldEncryption(FieldCipher.Create(FieldCipher.GenerateKey()));
        return new AppDbContext(options.Options, new ModelOnlyTenantContext());
    }

    private static IEnumerable<(string FullPath, string RelativePath)> SourceFiles()
    {
        var root = FindBackendRoot();
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(f => (FullPath: f, RelativePath: Path.GetRelativePath(root, f).Replace('\\', '/')))
            .Where(f => !f.RelativePath.Contains("/obj/") && !f.RelativePath.Contains("/bin/") &&
                        !f.RelativePath.Contains("/Migrations/"));
    }

    private static string FindBackendRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Workora.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Workora.slnx not found above the test output folder.");
    }

    private sealed class ModelOnlyTenantContext : ITenantContext
    {
        public int? TenantId => null;
        public Guid? TenantUuid => null;
        public TenantStatus? TenantStatus => null;
        public int? CompanyId => null;
        public Guid? CompanyUuid => null;
        public IReadOnlyCollection<int> AllowedCompanyIds => Array.Empty<int>();
        public bool IsPlatformUser => false;
        public bool IsSupportMode => false;
        public bool IsSupportWriteAllowed => false;
        public bool IsSystem => true;
        public bool BypassTenantFilter => true;
        public bool HasTenant => false;
        public bool CanViewSensitiveData => true;
    }

    /// <summary>
    /// Every table a migration after <c>AddTenantHardening</c> creates with <c>tenant_id</c> gets the <c>tenant_isolation</c> policy in
    /// some migration (§5.5), normally through <see cref="TenantIsolationMigrations.AddTenantIsolation"/>. Tables that existed before
    /// were covered by the hardening migration itself.
    /// </summary>
    [Fact]
    public void Every_tenant_table_gets_row_level_security()
    {
        const string hardening = "20261203082956_AddTenantHardening";
        var migrations = typeof(AppDbContext).Assembly.GetTypes()
            .Where(t => typeof(Migration).IsAssignableFrom(t) && !t.IsAbstract)
            .Where(t => t.GetCustomAttribute<MigrationAttribute>()?.Id is { } id && string.CompareOrdinal(id, hardening) > 0)
            .ToList();
        migrations.Should().NotBeEmpty();

        var created = new HashSet<string>(StringComparer.Ordinal);
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in migrations)
        {
            foreach (var op in ((Migration)Activator.CreateInstance(type)!).UpOperations)
            {
                if (op is CreateTableOperation table && table.Columns.Any(c => c.Name == "tenant_id")) created.Add(table.Name);
                else if (op is AddColumnOperation column && column.Name == "tenant_id") created.Add(column.Table);
                else if (op is SqlOperation sql)
                    foreach (Match m in Regex.Matches(sql.Sql, @"CREATE POLICY tenant_isolation ON (\w+)")) covered.Add(m.Groups[1].Value);
            }
        }

        created.Should().NotBeEmpty();
        created.Except(covered).Should().BeEmpty("a migration that creates a tenant table must call migrationBuilder.AddTenantIsolation(table)");
    }
}
