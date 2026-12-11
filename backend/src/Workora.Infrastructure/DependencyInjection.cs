using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Infrastructure.Ai;
using Workora.Infrastructure.Authentication;
using Workora.Infrastructure.Caching;
using Workora.Infrastructure.Email;
using Workora.Infrastructure.Push;
using Workora.Infrastructure.Security;
using Workora.Infrastructure.Sms;
using Workora.Infrastructure.Services;
using Workora.Infrastructure.Storage;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.Infrastructure;

/// <summary>
/// Provides extension methods for setting up dependency injection for the Infrastructure layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers Infrastructure layer services such as JWT authentication, password hashing, Cloudinary storage, and email.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration configuration root.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        // Emails are queued by the application and sent by the background sender through this transport (Email:Delivery).
        var email = configuration.GetSection(EmailDeliverySettings.SectionName).Get<EmailDeliverySettings>() ?? new EmailDeliverySettings();
        services.AddSingleton<IEmailTransport>(sp => EmailTransportFactory.Create(email, sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));
        // Texts are queued by the application and sent by the background sender through this transport (Sms:Delivery, FR-37.2).
        var sms = configuration.GetSection(SmsDeliverySettings.SectionName).Get<SmsDeliverySettings>() ?? new SmsDeliverySettings();
        services.AddSingleton(configuration.GetSection("PlaceLookup").Get<Geo.PlaceLookupSettings>() ?? new Geo.PlaceLookupSettings());
        services.AddSingleton<IPlaceLookup, Geo.OpenStreetMapPlaceLookup>();
        services.AddSingleton<ISmsTransport>(sp => SmsTransportFactory.Create(sms, sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));
        // Browser push (Push:PublicKey and Push:PrivateKey; off without them). Messages wait in memory for PushHostedService (FR-37.2).
        var push = configuration.GetSection(PushSettings.SectionName).Get<PushSettings>() ?? new PushSettings();
        services.AddSingleton<IPushSender>(sp => new WebPushSender(push, sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<WebPushSender>>()));
        services.AddSingleton<IPushQueue, PushQueue>();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());

        services.AddSingleton<IAppLinkBuilder, AppLinkBuilder>();

        // QR point codes are signed with keys derived from QrPunch:SigningSecret, or the JWT secret when that is not set (FR-17.6).
        services.AddSingleton<Application.Features.QrPoints.Common.IQrCodeKeys>(new QrCodeKeys(
            configuration[QrCodeKeySettings.SigningSecret] is { Length: > 0 } qrSecret ? qrSecret : configuration[QrCodeKeySettings.JwtSecret]));

        // The assistant's Claude connection stays off until Ai:Anthropic:ApiKey is set.
        var claude = configuration.GetSection(AssistantLimits.ClaudeSection).Get<ClaudeSettings>() ?? new ClaudeSettings();
        services.AddSingleton<IAssistantModel>(new ClaudeAssistantModel(claude));

        services.Configure<CloudinarySettings>(configuration.GetSection(CloudinarySettings.SectionName));
        // Local disk storage is for development and automated tests; everything else uses Cloudinary.
        if (string.Equals(configuration["Storage:Provider"], "Local", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IFileStorageService, LocalFileStorageService>();
        }
        else
        {
            services.AddScoped<IFileStorageService, CloudinaryFileStorageService>();
        }

        var useRedis = configuration.GetValue<bool>("CacheSettings:UseRedis");
        if (useRedis)
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration.GetValue<string>("CacheSettings:RedisConnectionString");
            });
            services.AddSingleton<RedisCacheService>();
            services.AddScoped<ICacheService>(sp => new TenantAwareCacheService(
                sp.GetRequiredService<RedisCacheService>(), sp.GetRequiredService<ITenantContext>()));
        }
        else
        {
            services.AddMemoryCache();
            services.AddSingleton<MemoryCacheService>();
            services.AddScoped<ICacheService>(sp => new TenantAwareCacheService(
                sp.GetRequiredService<MemoryCacheService>(), sp.GetRequiredService<ITenantContext>()));
        }

        return services;
    }
}
