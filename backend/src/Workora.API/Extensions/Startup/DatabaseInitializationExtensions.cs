using Microsoft.EntityFrameworkCore;
using Workora.Persistence;
using Workora.Persistence.Seeders;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Database migrations and seed data at start-up.
/// </summary>
public static class DatabaseInitializationExtensions
{
    /// <summary>
    /// Applies pending migrations (relational databases only) and runs the seeder. A failure is logged and does not stop the API.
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
                await DatabaseMigrator.MigrateAsync(context, app.Configuration);
            }

            var seeder = services.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
        catch (Exception ex)
        {
            var appLogger = services.GetRequiredService<ILogger<Program>>();
            appLogger.LogError(ex, StartupLogMessages.ErrorOccurredDuringDatabaseMigrationOr);
        }
    }
}
