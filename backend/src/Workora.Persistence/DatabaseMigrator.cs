using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Workora.Persistence.Services;

namespace Workora.Persistence;

/// <summary>
/// Applies migrations at startup. With row-level security the app connects as a role that cannot change the schema,
/// so migrations use <c>ConnectionStrings:MigrationConnection</c> (the table owner) when it is set.
/// </summary>
public static class DatabaseMigrator
{
    /// <summary>Applies pending migrations.</summary>
    /// <param name="context">The application's context (used when no migration connection is configured).</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async Task MigrateAsync(AppDbContext context, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var migrationConnection = configuration.GetConnectionString("MigrationConnection");
        if (string.IsNullOrWhiteSpace(migrationConnection))
        {
            await context.Database.MigrateAsync(cancellationToken);
            return;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(migrationConnection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var owner = new AppDbContext(options, SystemTenantContext.Instance);
        await owner.Database.MigrateAsync(cancellationToken);
    }
}
