using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Repositories;

/// <summary>Leave encashment requests.</summary>
public class LeaveEncashmentRepository : GenericRepository<LeaveEncashment>, ILeaveEncashmentRepository
{
    /// <summary>Creates the repository.</summary>
    public LeaveEncashmentRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<LeaveEncashment> WithDetails() =>
        _dbContext.Set<LeaveEncashment>().Include(e => e.Employee).Include(e => e.LeaveType);

    /// <inheritdoc />
    public async Task<List<LeaveEncashment>> GetForCompanyAsync(int companyId, LeaveEncashmentStatus? status, int? employeeId, CancellationToken cancellationToken = default) =>
        await WithDetails()
            .Where(e => e.CompanyId == companyId && (status == null || e.Status == status) && (employeeId == null || e.EmployeeId == employeeId))
            .OrderByDescending(e => e.RequestedAt).ThenByDescending(e => e.Id)
            .Take(LeaveEncashmentLimits.MaxListed)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<LeaveEncashment?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default) =>
        WithDetails().FirstOrDefaultAsync(e => e.CompanyId == companyId && e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<List<LeaveEncashment>> GetStandingAsync(int employeeId, int year, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LeaveEncashment>()
            .Where(e => e.EmployeeId == employeeId && e.Year == year
                && (e.Status == LeaveEncashmentStatus.Pending || e.Status == LeaveEncashmentStatus.Approved))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<LeaveEncashment>> GetPayableAsync(int companyId, DateTimeOffset before, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LeaveEncashment>()
            .Where(e => e.CompanyId == companyId && e.Status == LeaveEncashmentStatus.Approved && e.PayrollRunId == null && e.DecidedAt < before)
            .OrderBy(e => e.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<LeaveEncashment>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LeaveEncashment>().Where(e => e.PayrollRunId == payrollRunId).ToListAsync(cancellationToken);
}
