using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Repository implementation for <see cref="FinancialYear"/>.</summary>
public class FinancialYearRepository : GenericRepository<FinancialYear>, IFinancialYearRepository
{
    /// <summary>Initializes a new instance of the <see cref="FinancialYearRepository"/> class.</summary>
    public FinancialYearRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<FinancialYear>> GetForCompanyAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<FinancialYear>()
            .Where(f => f.CompanyId == companyId)
            .OrderBy(f => f.StartDate)
            .ToListAsync(cancellationToken);
}
