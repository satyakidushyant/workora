using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Repository of financial years.</summary>
public interface IFinancialYearRepository : IRepository<FinancialYear>
{
    /// <summary>All the company's years (tracked), oldest first.</summary>
    Task<List<FinancialYear>> GetForCompanyAsync(int companyId, CancellationToken cancellationToken = default);
}
