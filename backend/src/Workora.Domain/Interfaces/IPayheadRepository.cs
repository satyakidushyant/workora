using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Repository of payheads.</summary>
public interface IPayheadRepository : IRepository<Payhead>
{
    /// <summary>All the company's payheads (tracked).</summary>
    Task<List<Payhead>> GetForCompanyAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>For each component code in the company's salary structures, the number of structures using it (codes in capitals).</summary>
    Task<Dictionary<string, int>> GetStructureUsageAsync(int companyId, CancellationToken cancellationToken = default);
}
