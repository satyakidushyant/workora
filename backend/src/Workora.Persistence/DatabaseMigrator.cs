using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Workora.Persistence.Security;
using Workora.Persistence.Services;

namespace Workora.Persistence;

/// <summary>
/// Applies migrations at startup. With row-level security the app connects as a role that cannot change the schema,
/// so migrations use <c>ConnectionStrings:MigrationConnection</c> (the table owner) when it is set.
/// </summary>
public static class DatabaseMigrator
{
    /// <summary>Applies pending migrations, then encrypts bank and identity numbers that are not under the current key yet.</summary>
    /// <param name="context">The application's context (used when no migration connection is configured).</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What the encryption step changed.</returns>
    public static async Task<FieldEncryptionResult> MigrateAsync(AppDbContext context, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var cipher = FieldEncryptionOptions.ReadCipher(configuration);
        var migrationConnection = configuration.GetConnectionString("MigrationConnection");
        if (string.IsNullOrWhiteSpace(migrationConnection))
        {
            await context.Database.MigrateAsync(cancellationToken);
            var own = (DbContextOptions<AppDbContext>)context.GetService<IDbContextOptions>();
            await using var system = new AppDbContext(own, SystemTenantContext.Instance);
            return await FieldEncryptionUpgrade.RunAsync(system, cipher, cancellationToken);
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(migrationConnection)
            .UseSnakeCaseNamingConvention();
        options.UseFieldEncryption(cipher);
        await using var owner = new AppDbContext(options.Options, SystemTenantContext.Instance);
        await owner.Database.MigrateAsync(cancellationToken);
        return await FieldEncryptionUpgrade.RunAsync(owner, cipher, cancellationToken);
    }
}
