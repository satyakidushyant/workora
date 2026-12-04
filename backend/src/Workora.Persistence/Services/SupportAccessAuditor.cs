using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Logging;

namespace Workora.Persistence.Services;

/// <summary>
/// Writes support-mode audit rows into the tenant's <c>audit_logs</c> using its own system-scope context, so the
/// rows are saved even when the request itself is read-only or fails.
/// </summary>
public sealed class SupportAccessAuditor : ISupportAccessAuditor
{
    /// <summary>Audit action for opening a tenant in support mode.</summary>
    public const string AccessAction = "SupportAccess";

    /// <summary>Audit action for a write request in support mode.</summary>
    public const string WriteAction = "SupportWrite";

    private static readonly HashSet<string> ReadMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS" };

    private static readonly TimeSpan AccessWindow = TimeSpan.FromMinutes(30);

    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ICacheService _cache;
    private readonly ILogger<SupportAccessAuditor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportAccessAuditor"/> class.
    /// </summary>
    public SupportAccessAuditor(DbContextOptions<AppDbContext> options, ICacheService cache, ILogger<SupportAccessAuditor> logger)
    {
        _options = options;
        _cache = cache;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RecordAsync(SupportAccessEntry entry, CancellationToken cancellationToken = default)
    {
        var isWrite = !ReadMethods.Contains(entry.Method);
        var windowKey = $"p:support-access:{entry.TenantId}:{entry.UserUuid}";
        var recordAccess = await _cache.GetAsync<bool?>(windowKey, cancellationToken) != true;

        if (!recordAccess && !isWrite)
        {
            return;
        }

        try
        {
            await using var db = new AppDbContext(_options, SystemTenantContext.Instance);
            var userId = Guid.TryParse(entry.UserUuid, out var uuid)
                ? await db.Users.Where(u => u.Uuid == uuid).Select(u => (int?)u.Id).FirstOrDefaultAsync(cancellationToken)
                : null;

            var details = JsonSerializer.Serialize(new
            {
                entry.Method,
                entry.Path,
                entry.Reason,
                entry.WriteAllowed
            });

            if (recordAccess)
            {
                db.AuditLogs.Add(CreateRow(AccessAction, entry, userId, details));
            }

            if (isWrite)
            {
                db.AuditLogs.Add(CreateRow(WriteAction, entry, userId, details));
            }

            await db.SaveChangesAsync(cancellationToken);

            if (recordAccess)
            {
                await _cache.SetAsync<bool?>(windowKey, true, AccessWindow, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Auditing must not take the request down; the middleware also writes a warning log line.
            _logger.LogError(ex, TenancyLogMessages.CouldNotWriteSupportAccessAudit, entry.TenantId);
        }
    }

    private static AuditLog CreateRow(string action, SupportAccessEntry entry, int? userId, string details)
    {
        var row = AuditLog.Create(
            action,
            "Tenant",
            entry.TenantId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            userId,
            entry.UserEmail,
            newValues: details,
            ipAddress: entry.IpAddress,
            userAgent: entry.UserAgent,
            viaSupport: true);
        row.AssignTenant(entry.TenantId);
        return row;
    }
}
