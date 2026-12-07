using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IAssetRepository"/>.</summary>
public class AssetRepository : GenericRepository<Asset>, IAssetRepository
{
    /// <summary>Initializes a new instance of the <see cref="AssetRepository"/> class.</summary>
    public AssetRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Asset> Items, int TotalCount)> GetPagedAsync(int companyId, AssetStatus? status, string? category,
        int? holderEmployeeId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Asset>().AsNoTracking().Where(a => a.CompanyId == companyId);
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(a => a.Category == category.Trim());
        if (holderEmployeeId.HasValue)
            query = query.Where(a => a.Assignments.Any(x => x.ReturnedDate == null && x.EmployeeId == holderEmployeeId.Value));
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(a => a.Name.ToLower().Contains(term) || a.AssetTag.ToLower().Contains(term)
                || (a.SerialNumber != null && a.SerialNumber.ToLower().Contains(term))
                || a.Assignments.Any(x => x.ReturnedDate == null && ((x.Employee.FirstName + " " + x.Employee.LastName).ToLower().Contains(term)
                    || x.Employee.EmployeeCode.ToLower().Contains(term))));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(a => a.Assignments.Where(x => x.ReturnedDate == null)).ThenInclude(x => x.Employee)
            .OrderBy(a => a.AssetTag)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<AssetStatus, int>> CountByStatusAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Asset>().AsNoTracking().Where(a => a.CompanyId == companyId)
            .GroupBy(a => a.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

    /// <inheritdoc />
    public async Task<Asset?> GetWithAssignmentsAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Asset>()
            .Include(a => a.Assignments).ThenInclude(x => x.Employee)
            .Include(a => a.Repairs)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> TagExistsAsync(int companyId, string assetTag, int? exceptId, CancellationToken cancellationToken = default)
    {
        var tag = Asset.NormalizeTag(assetTag);
        return await _dbContext.Set<Asset>().AnyAsync(a => a.CompanyId == companyId && a.AssetTag == tag && a.Id != (exceptId ?? 0), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetCategoriesAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Asset>().AsNoTracking().Where(a => a.CompanyId == companyId)
            .Select(a => a.Category).Distinct().OrderBy(c => c).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssetAssignment>> GetAssignmentsByEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AssetAssignment>().AsNoTracking()
            .Include(x => x.Asset)
            .Where(x => x.EmployeeId == employeeId)
            .OrderBy(x => x.ReturnedDate != null).ThenByDescending(x => x.AssignedDate).ThenByDescending(x => x.Id)
            .Take(500)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetRepair>> GetRepairsAsync(int companyId, bool openOnly, int? year, int max, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<AssetRepair>().AsNoTracking().Include(r => r.Asset).Where(r => r.Asset.CompanyId == companyId);
        if (openOnly)
            query = query.Where(r => r.ReturnedDate == null);
        if (year.HasValue)
            query = query.Where(r => r.SentDate >= new DateOnly(year.Value, 1, 1) && r.SentDate <= new DateOnly(year.Value, 12, 31));
        return await query.OrderBy(r => r.ReturnedDate != null).ThenByDescending(r => r.SentDate).ThenByDescending(r => r.Id)
            .Take(max).ToListAsync(cancellationToken);
    }
}
