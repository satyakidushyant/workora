namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Permanently deletes a cancelled tenant's data (MultiTenancy_Architecture.md §9.3).
/// </summary>
public interface ITenantDataPurger
{
    /// <summary>
    /// Deletes every row of the tenant in one transaction and marks the tenant as purged.
    /// The tenant must be cancelled; the tenant row is kept as a platform record without contact details.
    /// </summary>
    /// <param name="tenantId">The tenant id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of rows deleted per table.</returns>
    Task<IReadOnlyDictionary<string, int>> PurgeAsync(int tenantId, CancellationToken cancellationToken = default);
}
