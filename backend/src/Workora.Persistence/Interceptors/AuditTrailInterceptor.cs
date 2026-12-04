using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Auditing;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Interceptors;

/// <summary>
/// Writes the audit trail: after every save made for a person (not the system scope) it records each record added, changed,
/// deleted or restored, by whom, from where, with the changed fields before and after. Secrets are masked and noise fields
/// left out (<see cref="AuditRules"/>). A failure to write the trail is logged and never undoes the change itself.
/// </summary>
public sealed class AuditTrailInterceptor : SaveChangesInterceptor
{
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IClientInfo _client;
    private readonly ILogger<AuditTrailInterceptor> _logger;
    private readonly List<Pending> _pending = new();
    private (int Id, string Email)? _actor;
    private bool _actorResolved;
    private bool _writing;

    /// <summary>Initializes a new instance of the <see cref="AuditTrailInterceptor"/> class.</summary>
    public AuditTrailInterceptor(ITenantContext tenant, ICurrentUserService currentUser, IClientInfo client, ILogger<AuditTrailInterceptor> logger)
    {
        _tenant = tenant;
        _currentUser = currentUser;
        _client = client;
        _logger = logger;
    }

    private sealed record Pending(EntityEntry Entry, string Action, string Record, string? Key, int TenantId, int? CompanyId, string? Old, string? New);

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WriteAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    /// <inheritdoc />
    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await WriteAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (!_writing) _pending.Clear();
        base.SaveChangesFailed(eventData);
    }

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (!_writing) _pending.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void Collect(DbContext? context)
    {
        if (context == null || _writing || _tenant.IsSystem) return;
        _pending.Clear();
        context.ChangeTracker.DetectChanges();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;
            if (entry.Metadata.IsOwned()) continue;
            var record = entry.Metadata.ClrType.Name;
            if (AuditRules.SkippedRecords.Contains(record)) continue;

            var tenantId = (entry.Entity as ITenantEntity)?.TenantId is int t and > 0 ? t
                : (entry.Entity as ITenantOptional)?.TenantId ?? _tenant.TenantId;
            if (tenantId is not int tenant) continue;
            var companyId = entry.Entity is ICompanyScoped scoped && scoped.CompanyId > 0 ? scoped.CompanyId : _tenant.CompanyId;

            var item = Describe(entry, record);
            if (item == null) continue;
            var key = entry.State == EntityState.Added ? null : Key(entry);
            _pending.Add(new Pending(entry, item.Value.Action, record, key, tenant, companyId, item.Value.Old, item.Value.New));
        }
    }

    private static (string Action, string? Old, string? New)? Describe(EntityEntry entry, string record)
    {
        var props = entry.Properties.Where(p => !AuditRules.IsNoise(record, p.Metadata.Name)).ToList();
        switch (entry.State)
        {
            case EntityState.Added:
                return (AuditLimits.Created, null, AuditRules.Serialize(Values(props.Where(p => p.CurrentValue != null), current: true)));
            case EntityState.Deleted:
                return (AuditLimits.Deleted, AuditRules.Serialize(Values(props.Where(p => p.OriginalValue != null), current: false)), null);
        }

        var changed = props.Where(p => p.IsModified && !Equals(Provider(p, p.OriginalValue), Provider(p, p.CurrentValue))).ToList();
        if (changed.Count == 0) return null;
        var action = AuditLimits.Updated;
        var softDelete = changed.FirstOrDefault(p => p.Metadata.Name == nameof(ISoftDeletable.IsDeleted));
        if (softDelete != null && entry.Entity is ISoftDeletable)
        {
            action = softDelete.CurrentValue is true ? AuditLimits.Deleted : AuditLimits.Restored;
            changed = changed.Where(p => p.Metadata.Name is not (nameof(ISoftDeletable.IsDeleted) or nameof(ISoftDeletable.DeletedAt) or nameof(ISoftDeletable.DeletedBy))).ToList();
        }
        return (action, AuditRules.Serialize(Values(changed, current: false)), AuditRules.Serialize(Values(changed, current: true)));
    }

    private static object? Provider(PropertyEntry p, object? value)
    {
        // Enums are kept so they are written by name; value objects (e.g. an email) become their stored value.
        if (value is null or Enum) return value;
        var converter = p.Metadata.GetValueConverter() ?? p.Metadata.GetTypeMapping().Converter;
        return converter == null ? value : converter.ConvertToProvider(value);
    }

    private static Dictionary<string, string?> Values(IEnumerable<PropertyEntry> props, bool current) =>
        props.ToDictionary(p => p.Metadata.Name, p => AuditRules.Value(p.Metadata.Name, Provider(p, current ? p.CurrentValue : p.OriginalValue)));

    private static string? Key(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key == null) return null;
        var parts = key.Properties.Select(p => entry.Property(p.Name).CurrentValue ?? entry.Property(p.Name).OriginalValue).ToList();
        return parts.Any(v => v == null) ? null : string.Join(":", parts.Select(AuditRules.Format));
    }

    private async Task<(int Id, string Email)?> ActorAsync(DbContext context, CancellationToken cancellationToken)
    {
        if (_actorResolved) return _actor;
        _actorResolved = true;
        if (_currentUser.UserId is not Guid uuid) return null;
        var user = await context.Set<User>().IgnoreQueryFilters().AsNoTracking().Where(u => u.Uuid == uuid)
            .Select(u => new { u.Id, u.Email }).FirstOrDefaultAsync(cancellationToken);
        _actor = user == null ? null : (user.Id, user.Email.Value);
        return _actor;
    }

    private async Task WriteAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context == null || _writing || _pending.Count == 0) return;
        var items = _pending.ToList();
        _pending.Clear();
        _writing = true;
        try
        {
            var actor = await ActorAsync(context, cancellationToken);
            var at = DateTimeOffset.UtcNow;
            foreach (var p in items)
            {
                var log = AuditLog.Create(p.Action, p.Record, p.Key ?? Key(p.Entry), actor?.Id, actor?.Email, p.Old, p.New, _client.IpAddress, _client.UserAgent,
                    p.CompanyId, _tenant.IsSupportMode, at);
                log.AssignTenant(p.TenantId);
                context.Set<AuditLog>().Add(log);
            }
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Could not write {Count} audit entries", items.Count);
            foreach (var e in context.ChangeTracker.Entries<AuditLog>().Where(e => e.State == EntityState.Added).ToList()) e.State = EntityState.Detached;
        }
        finally
        {
            _writing = false;
        }
    }
}
