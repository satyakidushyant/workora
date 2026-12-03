namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Result of one lifecycle run.
/// </summary>
/// <param name="Expired">Tenants whose trial expired.</param>
/// <param name="PastDue">Tenants that became past due.</param>
/// <param name="Suspended">Tenants suspended after the grace period.</param>
public sealed record TenantLifecycleResult(int Expired, int PastDue, int Suspended, int Purged = 0);
