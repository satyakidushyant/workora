namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Write side of <see cref="ITenantContext"/>. Used only by the middleware, sign-in handlers, seeders, jobs and tests.
/// </summary>
public interface ITenantContextSetter
{
    /// <summary>Sets a tenant scope (tenant user or platform support mode).</summary>
    void SetTenant(TenantContextSnapshot snapshot);

    /// <summary>Sets platform scope for a platform user outside support mode (filters bypassed).</summary>
    void SetPlatform();

    /// <summary>Runs as the system: filters bypassed, no automatic tenant stamping.</summary>
    void SetSystem();

    /// <summary>
    /// Adds a company the current request has just created to the allowed companies of this request,
    /// so rows of the new company can be written in the same request. No effect without a tenant.
    /// </summary>
    void AddAllowedCompany(int companyId);
}
