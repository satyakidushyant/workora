using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Platform broadcasts (FR-37.5) and whom they can reach. Used only in platform scope, which sees every organization.</summary>
public interface IPlatformBroadcastRepository : IGenericRepository<PlatformBroadcast>
{
    /// <summary>Broadcasts, newest first.</summary>
    Task<(List<PlatformBroadcast> Items, int Total)> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// Organizations still on Workora (not cancelled): all of them, or those with these uuids.
    /// </summary>
    Task<List<BroadcastTenant>> GetTenantsAsync(IReadOnlyCollection<Guid>? uuids, CancellationToken cancellationToken = default);

    /// <summary>Names of these organizations by id, cancelled ones included.</summary>
    Task<Dictionary<int, (Guid Uuid, string Name)>> GetTenantNamesAsync(IReadOnlyCollection<int> tenantIds, CancellationToken cancellationToken = default);

    /// <summary>The active users holding the TenantAdmin role in these organizations, with their email when they have one.</summary>
    Task<List<BroadcastRecipient>> GetTenantAdminsAsync(IReadOnlyCollection<int> tenantIds, CancellationToken cancellationToken = default);
}

/// <summary>An organization a broadcast can go to.</summary>
public sealed record BroadcastTenant(int Id, Guid Uuid, string Name, string Code, TenantStatus Status);

/// <summary>A TenantAdmin a broadcast goes to.</summary>
public sealed record BroadcastRecipient(int TenantId, int UserId, string? Email, string Name);

