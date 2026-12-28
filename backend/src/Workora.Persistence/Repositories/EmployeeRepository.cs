using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for <see cref="Employee"/> aggregates.
/// </summary>
public class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmployeeRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public EmployeeRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<Employee?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken = default)
    {
        var norm = nationalId.Trim().ToUpperInvariant();
        return await _dbContext.Employees
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Branch)
            .FirstOrDefaultAsync(e => e.NationalId == norm, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsNationalIdUniqueAsync(string nationalId, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var norm = nationalId.Trim().ToUpperInvariant();
        return !await _dbContext.Employees
            .AnyAsync(e => e.NationalId == norm && (!excludeId.HasValue || e.Id != excludeId.Value), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsEmailUniqueAsync(EmailAddress email, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.Employees
            .AnyAsync(e => e.Email == email && (!excludeId.HasValue || e.Id != excludeId.Value), cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasNextRecordAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _dbContext.Employees.IgnoreQueryFilters().AnyAsync(e => e.PreviousEmployeeId == employeeId && !e.IsDeleted, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetAllByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Employee?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Branch)
            .Include(e => e.Manager)
            .Include(e => e.EmergencyContacts)
            .Include(e => e.BankDetails)
            .FirstOrDefaultAsync(e => e.UserId == userId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Employee?> GetWithFullDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        await FullDetails().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<Employee?> GetWithFullDetailsAsync(Guid uuid, CancellationToken cancellationToken = default) =>
        await FullDetails().FirstOrDefaultAsync(e => e.Uuid == uuid, cancellationToken);

    private IQueryable<Employee> FullDetails() =>
        _dbContext.Employees
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Branch)
            .Include(e => e.Manager)
            .Include(e => e.User)
            .Include(e => e.EmergencyContacts)
            .Include(e => e.BankDetails)
            .Include(e => e.EmploymentHistory);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(int managerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Branch)
            .Where(e => e.ManagerId == managerId)
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetCountForCodeGenerationAsync(int year, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> FindByEmailsAsync(IReadOnlyCollection<string> emails, CancellationToken cancellationToken = default)
    {
        var values = new List<EmailAddress>();
        foreach (var email in emails)
        {
            try
            {
                values.Add(EmailAddress.Create(email));
            }
            catch (ArgumentException)
            {
                // Not an address: it cannot match anyone.
            }
        }

        if (values.Count == 0)
        {
            return [];
        }

        return await _dbContext.Employees.AsNoTracking().Where(e => values.Contains(e.Email)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> GetTakenNationalIdsAsync(IReadOnlyCollection<string> nationalIds, CancellationToken cancellationToken = default)
    {
        if (nationalIds.Count == 0)
        {
            return new HashSet<string>();
        }

        var ids = nationalIds.ToList();
        var taken = await _dbContext.Employees.AsNoTracking().Where(e => ids.Contains(e.NationalId)).Select(e => e.NationalId).ToListAsync(cancellationToken);
        return taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredQuery(searchTerm, departmentId, designationId, branchId, status, companyId);

        return await query
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetCountAsync(
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredQuery(searchTerm, departmentId, designationId, branchId, status, companyId);
        return await query.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetExportListAsync(
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredQuery(searchTerm, departmentId, designationId, branchId, status, companyId);
        return await query
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddEmergencyContactAsync(EmployeeEmergencyContact contact, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<EmployeeEmergencyContact>().AddAsync(contact, cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpsertBankDetailAsync(EmployeeBankDetail bankDetail, CancellationToken cancellationToken = default)
    {
        if (bankDetail.Id == 0)
        {
            await _dbContext.Set<EmployeeBankDetail>().AddAsync(bankDetail, cancellationToken);
        }
        else
        {
            _dbContext.Set<EmployeeBankDetail>().Update(bankDetail);
        }
    }

    /// <inheritdoc />
    public async Task<Employee?> GetByCodeAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        var code = employeeCode.Trim().ToUpper();
        return await _dbContext.Employees.FirstOrDefaultAsync(e => e.EmployeeCode.ToUpper() == code, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetIdsWithPanAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Employees.AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id) && e.Pan != null)
            .Select(e => e.Id)
            .ToHashSetAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(bool Pan, bool Uan, bool EsicNumber)> GetStatutoryIdClashesAsync(
        int excludeEmployeeId, string? pan, string? uan, string? esicNumber, CancellationToken cancellationToken = default)
    {
        var others = _dbContext.Employees.AsNoTracking().Where(e => e.Id != excludeEmployeeId);
        var panTaken = pan != null && await others.AnyAsync(e => e.Pan == pan, cancellationToken);
        var uanTaken = uan != null && await others.AnyAsync(e => e.Uan == uan, cancellationToken);
        var esicTaken = esicNumber != null && await others.AnyAsync(e => e.EsicNumber == esicNumber, cancellationToken);
        return (panTaken, uanTaken, esicTaken);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Employee> Items, int TotalCount)> GetWorkforceOnDateAsync(
        int companyId,
        DateOnly date,
        string? searchTerm,
        int? departmentId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredQuery(searchTerm, departmentId, null, null, null, null)
            .Where(e => e.CompanyId == companyId &&
                        e.HireDate <= date &&
                        (!e.TerminationDate.HasValue || e.TerminationDate.Value >= date));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    private IQueryable<Employee> BuildFilteredQuery(
        string? searchTerm,
        int? departmentId,
        int? designationId,
        int? branchId,
        EmploymentStatus? status,
        int? companyId)
    {
        var query = _dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Branch)
            .Include(e => e.Manager)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(e => (e.Department != null && e.Department.CompanyId == companyId.Value) ||
                                     (e.Branch != null && e.Branch.CompanyId == companyId.Value));
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            var nationalId = searchTerm.Trim().ToUpperInvariant(); // Encrypted, so only the whole number is found.
            query = query.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term) ||
                ((string)(object)e.Email).ToLower().Contains(term) ||
                e.NationalId == nationalId);
        }

        if (departmentId.HasValue)
        {
            query = query.Where(e => e.DepartmentId == departmentId.Value);
        }

        if (designationId.HasValue)
        {
            query = query.Where(e => e.DesignationId == designationId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(e => e.BranchId == branchId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(e => e.EmploymentStatus == status.Value);
        }

        return query;
    }
}
