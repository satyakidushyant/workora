using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Shift swap requests.
/// </summary>
public class ShiftSwapRepository : GenericRepository<ShiftSwap>, IShiftSwapRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftSwapRepository"/> class.
    /// </summary>
    public ShiftSwapRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<ShiftSwap> WithDetails() =>
        _dbContext.Set<ShiftSwap>()
            .Include(s => s.Requester)
            .Include(s => s.Colleague)
            .Include(s => s.RequesterShift)
            .Include(s => s.ColleagueShift);

    /// <inheritdoc />
    public async Task<List<ShiftSwap>> GetForCompanyAsync(int companyId, ShiftSwapStatus? status, int? employeeId, CancellationToken cancellationToken = default) =>
        await WithDetails()
            .Where(s => s.CompanyId == companyId && (status == null || s.Status == status)
                && (employeeId == null || s.RequesterId == employeeId || s.ColleagueId == employeeId))
            .OrderByDescending(s => s.RequestedAt).ThenByDescending(s => s.Id)
            .Take(ShiftSwapLimits.MaxListed)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<ShiftSwap?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default) =>
        WithDetails().FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<HashSet<int>> GetEmployeesWithOpenSwapAsync(int companyId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var open = await _dbContext.Set<ShiftSwap>()
            .Where(s => s.CompanyId == companyId && s.SwapDate == date
                && (s.Status == ShiftSwapStatus.WithColleague || s.Status == ShiftSwapStatus.WithHr))
            .Select(s => new { s.RequesterId, s.ColleagueId })
            .ToListAsync(cancellationToken);
        return open.SelectMany(s => new[] { s.RequesterId, s.ColleagueId }).ToHashSet();
    }
}
