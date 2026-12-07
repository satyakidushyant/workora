namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Lists tenants for background jobs, which then work inside one tenant at a time.
/// </summary>
public interface ITenantDirectory
{
    /// <summary>
    /// Ids of the tenants in use (trial, active or past due).
    /// </summary>
    Task<IReadOnlyList<int>> GetRunningTenantIdsAsync(CancellationToken cancellationToken = default);
}
