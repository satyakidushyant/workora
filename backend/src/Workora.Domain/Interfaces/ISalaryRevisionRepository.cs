using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Salary revisions and what deciding them needs.</summary>
public interface ISalaryRevisionRepository : IRepository<SalaryRevision>
{
    /// <summary>The company's revisions, newest first, with the employee, department and structures.</summary>
    Task<List<SalaryRevision>> GetForCompanyAsync(int companyId, SalaryRevisionStatus? status, int? employeeId, CancellationToken cancellationToken = default);

    /// <summary>One revision of the company, with the employee and structures.</summary>
    Task<SalaryRevision?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default);

    /// <summary>The employees of the company with a revision waiting for a decision.</summary>
    Task<HashSet<int>> GetEmployeesWithOpenRevisionAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>The latest month whose payroll is approved or paid, as year × 12 + month − 1; null when none is.</summary>
    Task<int?> GetLastPaidPeriodAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>The salaries in force on <paramref name="date"/> of the company's employees, with their structures.</summary>
    Task<List<EmployeeSalaryAssignment>> GetAssignmentsOnAsync(int companyId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>The company's employees still employed, with their departments.</summary>
    Task<List<Employee>> GetEmployeesAsync(int companyId, CancellationToken cancellationToken = default);
}
