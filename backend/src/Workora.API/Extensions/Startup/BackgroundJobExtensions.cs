using Workora.API.Services;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Hosted background services.
/// </summary>
public static class BackgroundJobExtensions
{
    /// <summary>
    /// Registers the tenant lifecycle and leave accrual jobs.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        services.AddHostedService<TenantLifecycleHostedService>();
        services.AddHostedService<LeaveAccrualHostedService>();
        services.AddHostedService<AuditArchiveHostedService>();
        services.AddHostedService<ShiftRosterHostedService>();
        services.AddHostedService<ReminderHostedService>();
        services.AddHostedService<EmailOutboxHostedService>();
        services.AddHostedService<SmsOutboxHostedService>();
        services.AddHostedService<PushHostedService>();
        return services;
    }
}
