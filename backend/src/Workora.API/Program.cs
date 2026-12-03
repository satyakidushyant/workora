// 03-12-2026 - Program.cs is only the composition root; each concern lives in Extensions/Startup.
using NLog;
using NLog.Web;
using Workora.API.Extensions.Startup;
using Workora.Application;
using Workora.Infrastructure;
using Workora.Persistence;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
logger.Debug("init main");

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddNLogLogging();

    builder.Services
        .AddConfigurationSettings(builder.Configuration)
        .AddApiPresentation()
        .AddSwaggerDocumentation()
        .AddApplication()
        .AddInfrastructure(builder.Configuration)
        .AddPersistence(builder.Configuration)
        .AddJwtAuthentication(builder.Configuration)
        .AddWorkoraAuthorization()
        .AddBackgroundJobs()
        .AddHealthMonitoring(builder.Configuration)
        .AddApiRateLimiting(builder.Configuration)
        .AddCorsPolicy();

    var app = builder.Build();

    await app.MigrateAndSeedDatabaseAsync();

    app.UseApiPipeline();
    app.MapApiEndpoints();

    app.Run();
}
catch (Exception exception)
{
    // NLog: catch set-up errors.
    logger.Error(exception, "Stopped program because of exception");
    throw;
}
finally
{
    // Flush and stop internal timers/threads before exit (avoids a segmentation fault on Linux).
    LogManager.Shutdown();
}
