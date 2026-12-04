using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for aggregations, analytics metrics, and dashboard queries.
/// </summary>
public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnalyticsRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public AnalyticsRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<(int TotalEmployees, int ActiveEmployees, int OnLeaveToday, int PresentToday, decimal MonthlyPayrollCost)> GetDashboardSummaryAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var total = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .CountAsync(e => e.Department != null && e.Department.CompanyId == companyId, cancellationToken);

        var active = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .CountAsync(e => e.Department != null && e.Department.CompanyId == companyId && e.EmploymentStatus == EmploymentStatus.Active, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var onLeave = await _dbContext.Set<LeaveRequest>()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .CountAsync(l => l.Employee.Department != null && l.Employee.Department.CompanyId == companyId && l.Status == LeaveRequestStatus.Approved && l.StartDate <= today && l.EndDate >= today, cancellationToken);

        var present = await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .CountAsync(a => a.Employee.Department != null && a.Employee.Department.CompanyId == companyId && a.AttendanceDate == today && a.Status != AttendanceStatus.Absent, cancellationToken);

        var currentMonth = DateTime.UtcNow.Month;
        var currentYear = DateTime.UtcNow.Year;
        var payrollCost = await _dbContext.Set<PayrollRun>()
            .Where(p => p.CompanyId == companyId && p.PeriodMonth == currentMonth && p.PeriodYear == currentYear && p.Status != PayrollStatus.Draft)
            .Select(p => p.TotalGrossPay)
            .FirstOrDefaultAsync(cancellationToken);

        return (total, active, onLeave, present, payrollCost);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, int>> GetHeadcountByDepartmentAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var counts = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .Where(e => e.Department != null && e.Department.CompanyId == companyId && e.EmploymentStatus == EmploymentStatus.Active)
            .GroupBy(e => e.Department!.Name)
            .Select(g => new { Department = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Department, g => g.Count, cancellationToken);

        return counts;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LeaveRequest>> GetUpcomingLeavesAsync(int companyId, int daysAhead = 7, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var targetDate = today.AddDays(daysAhead);

        return await _dbContext.Set<LeaveRequest>()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Include(l => l.LeaveType)
            .Where(l => l.Employee.Department != null && l.Employee.Department.CompanyId == companyId && l.Status == LeaveRequestStatus.Approved && l.StartDate >= today && l.StartDate <= targetDate)
            .OrderBy(l => l.StartDate)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(int TotalPresent, int OnTime, int Late, int CheckedOut)> GetTodayAttendanceMetricsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var records = await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.Employee.Department != null && a.Employee.Department.CompanyId == companyId && a.AttendanceDate == today)
            .ToListAsync(cancellationToken);

        var present = records.Count(r => r.Status != AttendanceStatus.Absent);
        var onTime = records.Count(r => r.Status == AttendanceStatus.Present);
        var late = records.Count(r => r.Status == AttendanceStatus.Late);
        var checkedOut = records.Count(r => r.CheckOutTime.HasValue);

        return (present, onTime, late, checkedOut);
    }
}
