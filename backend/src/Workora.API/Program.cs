// 03-12-2026 - Program.cs is only the composition root; each concern lives in Extensions/Startup.
using NLog;
using NLog.Web;
using Workora.API.Extensions.Startup;
using Workora.Application;
using Workora.Infrastructure;
using Workora.Persistence;

// `dotnet run --project backend/src/Workora.API -- --generate-push-keys` (or `dotnet Workora.API.dll --generate-push-keys`) prints a new VAPID key pair for Push:PublicKey and Push:PrivateKey, then stops (FR-37.2).
if (args.Contains("--generate-push-keys"))
{
    var (publicKey, privateKey) = Workora.Infrastructure.Push.WebPushCrypto.GenerateVapidKeys();
    Console.WriteLine($"Push__PublicKey={publicKey}");
    Console.WriteLine($"Push__PrivateKey={privateKey}");
    return;
}

// `--generate-encryption-key` prints a new key for the bank and identity numbers, then stops (FR-13.3).
if (args.Contains("--generate-encryption-key"))
{
    Console.WriteLine($"FieldEncryption__Key={Workora.Persistence.Security.FieldCipher.GenerateKey()}");
    return;
}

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
