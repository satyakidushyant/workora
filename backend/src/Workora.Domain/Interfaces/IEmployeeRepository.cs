using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="Employee"/> aggregate roots.
/// </summary>
public interface IEmployeeRepository : IRepository<Employee>
{
    /// <summary>
    /// Gets an employee by their unique national identification number.
    /// </summary>
    Task<Employee?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a national identification number is unique across all employees.
    /// </summary>
    Task<bool> IsNationalIdUniqueAsync(string nationalId, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an email is unique across all employees.
    /// </summary>
    Task<bool> IsEmailUniqueAsync(EmailAddress email, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the person moved to another company and this record is continued by a newer one there.
    /// </summary>
    Task<bool> HasNextRecordAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee by their linked user ID.
    /// </summary>
    Task<Employee?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every employee record linked to a user in the companies the caller may use (one per company the person works or
    /// worked in), without relations (read only).
    /// </summary>
    Task<IReadOnlyList<Employee>> GetAllByUserIdAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee with fully loaded relations (Department, Designation, Branch, Manager, Contacts, BankDetails).
    /// </summary>
    Task<Employee?> GetWithFullDetailsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee by uuid with the same relations as <see cref="GetWithFullDetailsAsync(int, CancellationToken)"/>, tracked.
    /// </summary>
    /// <param name="uuid">The employee's uuid.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The employee, or null when there is none the caller can see.</returns>
    Task<Employee?> GetWithFullDetailsAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets direct reporting employees for a given manager ID.
    /// </summary>
    Task<IReadOnlyList<Employee>> GetDirectReportsAsync(int managerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the total number of employees for auto-generating employee sequential codes.
    /// </summary>
    Task<int> GetCountForCodeGenerationAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Employees whose email is one of <paramref name="emails"/> (read-only); invalid addresses are ignored.</summary>
    Task<IReadOnlyList<Employee>> FindByEmailsAsync(IReadOnlyCollection<string> emails, CancellationToken cancellationToken = default);

    /// <summary>Which of <paramref name="nationalIds"/> (upper case) already belong to an employee.</summary>
    Task<IReadOnlySet<string>> GetTakenNationalIdsAsync(IReadOnlyCollection<string> nationalIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of employees with comprehensive filtering.
    /// </summary>
    Task<IReadOnlyList<Employee>> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of employees matching filters.
    /// </summary>
    Task<int> GetCountAsync(
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets filtered employees for export without pagination caps.
    /// </summary>
    Task<IReadOnlyList<Employee>> GetExportListAsync(
        string? searchTerm = null,
        int? departmentId = null,
        int? designationId = null,
        int? branchId = null,
        EmploymentStatus? status = null,
        int? companyId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an emergency contact for an employee.
    /// </summary>
    Task AddEmergencyContactAsync(EmployeeEmergencyContact contact, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or updates bank details for an employee.
    /// </summary>
    Task UpsertBankDetailAsync(EmployeeBankDetail bankDetail, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee by exact employee code (case-insensitive).
    /// </summary>
    Task<Employee?> GetByCodeAsync(string employeeCode, CancellationToken cancellationToken = default);

    /// <summary>Which of the given employees have a PAN on file.</summary>
    Task<IReadOnlySet<int>> GetIdsWithPanAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tells which of the given statutory numbers another employee of the tenant already uses.
    /// </summary>
    Task<(bool Pan, bool Uan, bool EsicNumber)> GetStatutoryIdClashesAsync(
        int excludeEmployeeId, string? pan, string? uan, string? esicNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one page of the company's employees who were employed on <paramref name="date"/>, with the total count.
    /// </summary>
    Task<(IReadOnlyList<Employee> Items, int TotalCount)> GetWorkforceOnDateAsync(
        int companyId,
        DateOnly date,
        string? searchTerm,
        int? departmentId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
