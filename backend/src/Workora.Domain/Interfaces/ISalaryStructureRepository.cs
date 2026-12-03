using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="SalaryStructure"/> and employee salary assignments.
/// </summary>
public interface ISalaryStructureRepository : IRepository<SalaryStructure>
{
    /// <summary>
    /// Gets salary structures for a company with component breakdowns.
    /// </summary>
    Task<IReadOnlyList<SalaryStructure>> GetByCompanyIdAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a salary structure by ID with loaded components.
    /// </summary>
    Task<SalaryStructure?> GetWithComponentsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the current active salary assignment for an employee.
    /// </summary>
    Task<EmployeeSalaryAssignment?> GetActiveEmployeeAssignmentAsync(int employeeId, DateOnly? date = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns a salary structure to an employee.
    /// </summary>
    Task AssignStructureAsync(EmployeeSalaryAssignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every salary assignment of an employee, newest first, with the structure and its components.
    /// </summary>
    Task<IReadOnlyList<EmployeeSalaryAssignment>> GetAssignmentHistoryAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the employee has an assignment that starts on or after <paramref name="date"/>.
    /// </summary>
    Task<bool> HasAssignmentStartingFromAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when another structure of the company already uses <paramref name="name"/> (case-insensitive).
    /// </summary>
    Task<bool> IsNameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default);
}
