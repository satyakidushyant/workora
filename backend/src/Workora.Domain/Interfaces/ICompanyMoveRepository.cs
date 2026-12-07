using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>What moving an employee to another company of the tenant needs to read and write.</summary>
public interface ICompanyMoveRepository
{
    /// <summary>The employee with department, designation, branch, bank details and emergency contacts.</summary>
    Task<Employee?> GetEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>These companies of the tenant, by name.</summary>
    Task<List<Company>> GetCompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The active departments of these companies, by name.</summary>
    Task<List<Department>> GetDepartmentsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The active branches of these companies, by name.</summary>
    Task<List<Branch>> GetBranchesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The designations of these departments, by title.</summary>
    Task<List<Designation>> GetDesignationsAsync(IReadOnlyCollection<int> departmentIds, CancellationToken cancellationToken = default);

    /// <summary>The people still employed in these companies, by name.</summary>
    Task<List<Employee>> GetCurrentEmployeesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The active salary structures of these companies, by name.</summary>
    Task<List<SalaryStructure>> GetStructuresAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The last month with approved or paid payroll (year * 12 + month - 1) of each company that has one.</summary>
    Task<Dictionary<int, int>> GetLastPaidPeriodsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>Loans and advances of the employee waiting for approval or still being repaid.</summary>
    Task<int> CountOpenLoansAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Assets assigned to the employee and not returned.</summary>
    Task<int> CountAssetsOutAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Whether the employee has an exit submitted or in clearance.</summary>
    Task<bool> HasOpenExitAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Whether the employee has a salary revision waiting for a decision.</summary>
    Task<bool> HasOpenRevisionAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>People still employed who report to the employee.</summary>
    Task<int> CountDirectReportsAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>A new employee code for the company: EMP-year-sequence, not yet used there.</summary>
    Task<string> NextEmployeeCodeAsync(int companyId, int year, CancellationToken cancellationToken = default);

    /// <summary>The record that continues this one in another company, if the person moved.</summary>
    Task<Employee?> GetNextRecordAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>An employee record with its company, as far as the caller may see it.</summary>
    Task<Employee?> GetRecordAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new employee record.</summary>
    Task AddEmployeeAsync(Employee employee, CancellationToken cancellationToken = default);

    /// <summary>Copies the bank accounts and emergency contacts of one record to another.</summary>
    Task CopyContactsAsync(Employee from, int toEmployeeId, CancellationToken cancellationToken = default);
}
