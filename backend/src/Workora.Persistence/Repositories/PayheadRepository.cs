using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Repository implementation for <see cref="Payhead"/>.</summary>
public class PayheadRepository : GenericRepository<Payhead>, IPayheadRepository
{
    /// <summary>Initializes a new instance of the <see cref="PayheadRepository"/> class.</summary>
    public PayheadRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<Payhead>> GetForCompanyAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Payhead>()
            .Where(p => p.CompanyId == companyId)
            .OrderBy(p => p.Type).ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Dictionary<string, int>> GetStructureUsageAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<SalaryComponent>()
            .Where(c => c.SalaryStructure.CompanyId == companyId && !c.SalaryStructure.IsDeleted)
            .Select(c => new { c.Code, c.SalaryStructureId })
            .Distinct()
            .ToListAsync(cancellationToken);
        return rows.GroupBy(r => r.Code.ToUpperInvariant()).ToDictionary(g => g.Key, g => g.Select(r => r.SalaryStructureId).Distinct().Count());
    }
}
