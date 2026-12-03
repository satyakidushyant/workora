namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Enforces the current subscription's seat and company limits (MultiTenancy_Architecture.md §8.3).
/// Both checks lock the tenant's current subscription row for the rest of the command, so two parallel
/// requests cannot both take the last seat.
/// </summary>
public interface IPlanLimitService
{
    /// <summary>
    /// Throws <c>422 PLAN_SEAT_CAP_EXCEEDED</c> when adding <paramref name="requested"/> active employees
    /// would exceed the seat limit. Does nothing outside a tenant scope or when the tenant has no subscription.
    /// </summary>
    Task EnsureSeatsAvailableAsync(int requested, CancellationToken cancellationToken = default);

    /// <summary>
    /// Throws <c>422 PLAN_COMPANY_CAP_EXCEEDED</c> when one more company would exceed the company limit.
    /// </summary>
    Task EnsureCompanySlotAvailableAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>Gets the number of seats in use (active employees across all companies of the tenant).</summary>
    Task<int> CountActiveSeatsAsync(int tenantId, CancellationToken cancellationToken = default);
}
