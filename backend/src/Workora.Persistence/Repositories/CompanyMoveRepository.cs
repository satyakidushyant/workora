using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>What moving an employee to another company of the tenant needs to read and write.</summary>
public class CompanyMoveRepository : ICompanyMoveRepository
{
    private readonly AppDbContext _db;

    /// <summary>Initializes a new instance of the repository.</summary>
    public CompanyMoveRepository(AppDbContext db) => _db = db;

    private IQueryable<Employee> Current() =>
        _db.Employees.Where(e => e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);

    /// <inheritdoc />
    public Task<Employee?> GetEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.Employees
            .Include(e => e.Company).Include(e => e.Department).Include(e => e.Designation).Include(e => e.Branch)
            .Include(e => e.BankDetails).Include(e => e.EmergencyContacts).Include(e => e.EmploymentHistory)
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

    /// <inheritdoc />
    public async Task<List<Company>> GetCompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _db.Companies.AsNoTracking().Where(c => companyIds.Contains(c.Id) && c.IsActive).OrderBy(c => c.Name).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Department>> GetDepartmentsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _db.Departments.AsNoTracking().Where(d => companyIds.Contains(d.CompanyId) && d.IsActive).OrderBy(d => d.Name).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Branch>> GetBranchesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _db.Branches.AsNoTracking().Where(b => companyIds.Contains(b.CompanyId) && b.IsActive).OrderBy(b => b.Name).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Designation>> GetDesignationsAsync(IReadOnlyCollection<int> departmentIds, CancellationToken cancellationToken = default) =>
        await _db.Designations.AsNoTracking().Where(d => departmentIds.Contains(d.DepartmentId) && d.IsActive).OrderBy(d => d.Title).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Employee>> GetCurrentEmployeesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await Current().AsNoTracking().Where(e => companyIds.Contains(e.CompanyId))
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<SalaryStructure>> GetStructuresAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _db.Set<SalaryStructure>().AsNoTracking().Where(s => companyIds.Contains(s.CompanyId) && s.IsActive).OrderBy(s => s.Name).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> GetLastPaidPeriodsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _db.Set<PayrollRun>()
            .Where(r => companyIds.Contains(r.CompanyId) && (r.Status == PayrollStatus.Approved || r.Status == PayrollStatus.Disbursed))
            .GroupBy(r => r.CompanyId)
            .Select(g => new { CompanyId = g.Key, Period = g.Max(r => r.PeriodYear * 12 + r.PeriodMonth - 1) })
            .ToDictionaryAsync(x => x.CompanyId, x => x.Period, cancellationToken);

    /// <inheritdoc />
    public Task<int> CountOpenLoansAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.LoanRecords.CountAsync(l => l.EmployeeId == employeeId && (l.Status == LoanStatus.PendingApproval || l.Status == LoanStatus.HrReviewed || l.Status == LoanStatus.Active), cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAssetsOutAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.Set<AssetAssignment>().CountAsync(a => a.EmployeeId == employeeId && a.ReturnedDate == null, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOpenExitAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.EmployeeExits.AnyAsync(x => x.EmployeeId == employeeId && (x.Status == ExitStatus.Submitted || x.Status == ExitStatus.InClearance), cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOpenRevisionAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.SalaryRevisions.AnyAsync(r => r.EmployeeId == employeeId
            && (r.Status == SalaryRevisionStatus.PendingHr || r.Status == SalaryRevisionStatus.PendingFinance), cancellationToken);

    /// <inheritdoc />
    public Task<int> CountDirectReportsAsync(int employeeId, CancellationToken cancellationToken = default) =>
        Current().CountAsync(e => e.ManagerId == employeeId, cancellationToken);

    /// <inheritdoc />
    public async Task<string> NextEmployeeCodeAsync(int companyId, int year, CancellationToken cancellationToken = default)
    {
        var codes = (await _db.Employees.Where(e => e.CompanyId == companyId).Select(e => e.EmployeeCode).ToListAsync(cancellationToken)).ToHashSet();
        var seq = codes.Count + 1;
        string code;
        while (codes.Contains(code = $"EMP-{year}-{seq:D4}")) seq++;
        return code;
    }

    /// <inheritdoc />
    public Task<Employee?> GetNextRecordAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.Employees.AsNoTracking().Include(e => e.Company).FirstOrDefaultAsync(e => e.PreviousEmployeeId == employeeId, cancellationToken);

    /// <inheritdoc />
    public Task<Employee?> GetRecordAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _db.Employees.AsNoTracking().Include(e => e.Company).FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

    /// <inheritdoc />
    public async Task AddEmployeeAsync(Employee employee, CancellationToken cancellationToken = default) =>
        await _db.Employees.AddAsync(employee, cancellationToken);

    /// <inheritdoc />
    public async Task CopyContactsAsync(Employee from, int toEmployeeId, CancellationToken cancellationToken = default)
    {
        foreach (var b in from.BankDetails)
            await _db.Set<EmployeeBankDetail>().AddAsync(EmployeeBankDetail.Create(toEmployeeId, b.BankName, b.AccountNumber, b.AccountHolderName,
                b.BranchCode, b.SwiftCode, b.IsPrimary), cancellationToken);
        foreach (var c in from.EmergencyContacts)
            await _db.Set<EmployeeEmergencyContact>().AddAsync(EmployeeEmergencyContact.Create(toEmployeeId, c.Name, c.Relationship, c.PhoneNumber,
                c.AlternativePhoneNumber, c.IsPrimary), cancellationToken);
    }
}
