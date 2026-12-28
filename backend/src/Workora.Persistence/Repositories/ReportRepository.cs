using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Reads the data behind the standard reports. Sums are taken in the database; the reports are worked out by the caller.
/// </summary>
public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public ReportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private IQueryable<Employee> People(IReadOnlyCollection<int> companyIds, int? managerId)
    {
        var q = _dbContext.Set<Employee>().AsNoTracking().Where(e => companyIds.Contains(e.CompanyId));
        return managerId.HasValue ? q.Where(e => e.ManagerId == managerId.Value) : q;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportCompanyEntry>> GetCompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Company>().AsNoTracking()
            .Where(c => companyIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new ReportCompanyEntry(c.Id, c.Name))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportPersonEntry>> GetPeopleAsync(IReadOnlyCollection<int> companyIds, int? managerId, CancellationToken cancellationToken = default) =>
        await People(companyIds, managerId)
            .Select(e => new ReportPersonEntry(e.Id, e.Uuid, e.CompanyId, e.FirstName, e.LastName, e.EmployeeCode, e.Department.Name, e.Branch.Name,
                e.Gender, e.EmploymentType, e.EmploymentStatus, e.HireDate, e.TerminationDate, e.TerminationReason, e.UpdatedAt))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportLeaveEntry>> GetLeaveAsync(IReadOnlyCollection<int> companyIds, int? managerId, int year,
        CancellationToken cancellationToken = default)
    {
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);
        var people = People(companyIds, managerId);
        return await _dbContext.Set<LeaveRequest>().AsNoTracking()
            .Where(r => r.StartDate >= from && r.StartDate <= to && people.Any(e => e.Id == r.EmployeeId))
            .Select(r => new ReportLeaveEntry(r.EmployeeId, r.Employee.CompanyId, r.Employee.Department.Name, r.LeaveType.Name, r.StartDate, r.DaysCount, r.Status))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportLeaveAllocationEntry>> GetLeaveAllocationsAsync(IReadOnlyCollection<int> companyIds, int? managerId, int year,
        CancellationToken cancellationToken = default)
    {
        // As the balance page shows it: a stored balance where there is one, otherwise the active type's annual quota.
        // Only people still in place count: leavers' unused days are not left to use.
        var people = People(companyIds, managerId)
            .Where(e => e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);
        var headcount = await people.GroupBy(e => e.CompanyId).Select(g => new { CompanyId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CompanyId, x => x.Count, cancellationToken);
        var stored = await _dbContext.Set<LeaveBalance>().AsNoTracking()
            .Where(b => b.Year == year && people.Any(e => e.Id == b.EmployeeId))
            .GroupBy(b => b.LeaveTypeId)
            .Select(g => new { LeaveTypeId = g.Key, Days = g.Sum(b => b.AllocatedDays), Count = g.Count() })
            .ToDictionaryAsync(x => x.LeaveTypeId, cancellationToken);
        var types = await _dbContext.Set<LeaveType>().AsNoTracking()
            .Where(t => companyIds.Contains(t.CompanyId))
            .Select(t => new { t.Id, t.CompanyId, t.Name, t.AnnualQuota, t.IsActive })
            .ToListAsync(cancellationToken);

        var rows = new List<ReportLeaveAllocationEntry>();
        foreach (var type in types)
        {
            var kept = stored.GetValueOrDefault(type.Id);
            var withoutBalance = Math.Max(0, headcount.GetValueOrDefault(type.CompanyId) - (kept?.Count ?? 0));
            var days = (kept?.Days ?? 0) + (type.IsActive ? type.AnnualQuota * withoutBalance : 0);
            if (days > 0 || type.IsActive) rows.Add(new ReportLeaveAllocationEntry(type.CompanyId, type.Name, days));
        }

        return rows;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportAttendanceEntry>> GetAttendanceAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var people = People(companyIds, managerId);
        var rows = await _dbContext.Set<AttendanceRecord>().AsNoTracking()
            .Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to && people.Any(e => e.Id == a.EmployeeId))
            .GroupBy(a => new { a.Employee.CompanyId, Department = a.Employee.Department.Name, a.Status })
            .Select(g => new { g.Key.CompanyId, g.Key.Department, g.Key.Status, Days = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new ReportAttendanceEntry(r.CompanyId, r.Department, r.Status, r.Days)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportPayrollEntry>> GetPayrollAsync(IReadOnlyCollection<int> companyIds, int fromYear, int fromMonth,
        CancellationToken cancellationToken = default)
    {
        var from = fromYear * 12 + fromMonth;
        var rows = await _dbContext.Set<Payslip>().AsNoTracking()
            .Where(p => companyIds.Contains(p.PayrollRun.CompanyId)
                && (p.PayrollRun.Status == PayrollStatus.Approved || p.PayrollRun.Status == PayrollStatus.Disbursed)
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= from)
            .GroupBy(p => new { p.PayrollRun.CompanyId, p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth, Department = p.Employee.Department.Name })
            .Select(g => new
            {
                g.Key.CompanyId, g.Key.PeriodYear, g.Key.PeriodMonth, g.Key.Department,
                Employees = g.Count(), Gross = g.Sum(p => p.GrossSalary), Deductions = g.Sum(p => p.TotalDeductions), Net = g.Sum(p => p.NetSalary)
            })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new ReportPayrollEntry(r.CompanyId, r.PeriodYear, r.PeriodMonth, r.Department, r.Employees, r.Gross, r.Deductions, r.Net)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportEmployeeRow>> GetEmployeeRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, int limit,
        CancellationToken cancellationToken = default) =>
        await People(companyIds, managerId)
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new ReportEmployeeRow(e.CompanyId, e.EmployeeCode, e.FirstName, e.LastName, e.Department.Name, e.Designation.Title, e.Branch.Name,
                e.Manager != null ? e.Manager.FirstName : null, e.Manager != null ? e.Manager.LastName : null, e.Gender, e.EmploymentType, e.EmploymentStatus,
                e.HireDate, e.TerminationDate))
            .Take(limit)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportLeaveRow>> GetLeaveRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to, int limit,
        CancellationToken cancellationToken = default)
    {
        var people = People(companyIds, managerId);
        return await _dbContext.Set<LeaveRequest>().AsNoTracking()
            .Where(r => r.StartDate >= from && r.StartDate <= to && people.Any(e => e.Id == r.EmployeeId))
            .OrderBy(r => r.StartDate).ThenBy(r => r.Id)
            .Select(r => new ReportLeaveRow(r.Employee.CompanyId, r.Employee.EmployeeCode, r.Employee.FirstName, r.Employee.LastName, r.Employee.Department.Name,
                r.Employee.Branch.Name, r.LeaveType.Name, r.StartDate, r.EndDate, r.DaysCount, r.Status, r.CreatedAt))
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportAttendanceRow>> GetAttendanceRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to,
        int limit, CancellationToken cancellationToken = default)
    {
        var people = People(companyIds, managerId);
        return await _dbContext.Set<AttendanceRecord>().AsNoTracking()
            .Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to && people.Any(e => e.Id == a.EmployeeId))
            .OrderBy(a => a.AttendanceDate).ThenBy(a => a.Id)
            .Select(a => new ReportAttendanceRow(a.Employee.CompanyId, a.Employee.EmployeeCode, a.Employee.FirstName, a.Employee.LastName, a.Employee.Department.Name,
                a.Employee.Branch.Name, a.AttendanceDate, a.Status, a.CheckInTime, a.CheckOutTime, a.WorkingHours, a.OvertimeHours))
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportOvertimeRow>> GetOvertimeRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to,
        int limit, CancellationToken cancellationToken = default)
    {
        var people = People(companyIds, managerId);
        return await _dbContext.Set<OvertimeRequest>().AsNoTracking()
            .Where(o => o.OvertimeDate >= from && o.OvertimeDate <= to && people.Any(e => e.Id == o.EmployeeId))
            .OrderBy(o => o.OvertimeDate).ThenBy(o => o.Id)
            .Select(o => new ReportOvertimeRow(o.Employee.CompanyId, o.Employee.EmployeeCode, o.Employee.FirstName, o.Employee.LastName, o.Employee.Department.Name,
                o.Employee.Branch.Name, o.OvertimeDate, o.StartTime, o.EndTime, o.HoursRequested, o.Status, o.PaidAmount))
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReportPayslipRow>> GetPayslipRowsAsync(IReadOnlyCollection<int> companyIds, int fromPeriod, int toPeriod, int limit,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Payslip>().AsNoTracking()
            .Where(p => companyIds.Contains(p.PayrollRun.CompanyId)
                && (p.PayrollRun.Status == PayrollStatus.Approved || p.PayrollRun.Status == PayrollStatus.Disbursed)
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= fromPeriod
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth <= toPeriod)
            .OrderBy(p => p.PayrollRun.PeriodYear).ThenBy(p => p.PayrollRun.PeriodMonth).ThenBy(p => p.EmployeeCode).ThenBy(p => p.Id)
            .Select(p => new ReportPayslipRow(p.PayrollRun.CompanyId, p.EmployeeCode, p.EmployeeName, p.Employee.Department.Name, p.Employee.Branch.Name,
                p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth, p.PaidDays, p.LopDays, p.GrossSalary, p.TotalDeductions, p.NetSalary))
            .Take(limit)
            .ToListAsync(cancellationToken);
}
