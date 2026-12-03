namespace Workora.Domain.Common;

/// <summary>
/// Marks a tenant entity that also belongs to one company (legal entity) inside the tenant.
/// Company-scoped rows are additionally filtered by the caller's allowed companies.
/// </summary>
public interface ICompanyScoped
{
    /// <summary>
    /// Gets the owning company identifier.
    /// </summary>
    int CompanyId { get; }
}
