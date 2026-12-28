using Microsoft.EntityFrameworkCore;
using Workora.Persistence;
using Workora.Persistence.Security;
using Workora.Persistence.Seeders;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Database migrations and seed data at start-up.
/// </summary>
public static class DatabaseInitializationExtensions
{
    /// <summary>
    /// Applies pending migrations (relational databases only) and runs the seeder. A failure is logged and does not stop the API,
    /// except a missing or wrong encryption key: running with one would mix data under two keys.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>A task that completes when migration and seeding have finished.</returns>
    public static async Task MigrateAndSeedDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<AppDbContext>();
            if (context.Database.IsRelational())
            {
                var result = await DatabaseMigrator.MigrateAsync(context, app.Configuration);
                if (result.Encrypted + result.Masked > 0)
                {
                    services.GetRequiredService<ILogger<Program>>().LogInformation(StartupLogMessages.PrivateNumbersEncrypted, result.Encrypted, result.Masked);
                }
            }

            var seeder = services.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
        catch (Exception ex) when (ex is not FieldEncryptionException)
        {
            var appLogger = services.GetRequiredService<ILogger<Program>>();
            appLogger.LogError(ex, StartupLogMessages.ErrorOccurredDuringDatabaseMigrationOr);
        }
    }
}
