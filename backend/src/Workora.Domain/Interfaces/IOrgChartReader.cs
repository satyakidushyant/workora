namespace Workora.Domain.Interfaces;

/// <summary>A company on the organization chart, with its uuid (the only id the API shows, FR-AC.17).</summary>
public sealed record OrgChartCompanyRow(int Id, Guid Uuid, string Name);

/// <summary>A person on the organization chart: an employee who has not left, with their own uuid and those of their company and department.</summary>
public sealed record OrgChartPersonRow(int Id, int CompanyId, string EmployeeCode, string FirstName, string LastName, string? DesignationTitle,
    int DepartmentId, int? ManagerId, string? BranchName, Guid CompanyUuid, Guid DepartmentUuid,
    Guid Uuid);

/// <summary>A department on the organization chart, with its own and its company's uuid.</summary>
public sealed record OrgChartDepartmentRow(int Id, int CompanyId, string Code, string Name, int? ParentDepartmentId, int? HeadEmployeeId,
    Guid Uuid, Guid CompanyUuid);

/// <summary>Reads what the organization chart (FR-08.3) shows, for the given companies of the caller's tenant.</summary>
public interface IOrgChartReader
{
    /// <summary>The companies, by id.</summary>
    /// <param name="companyIds">The companies.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The companies found.</returns>
    Task<IReadOnlyList<OrgChartCompanyRow>> CompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The employees of the companies who have not left.</summary>
    /// <param name="companyIds">The companies.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The people.</returns>
    Task<IReadOnlyList<OrgChartPersonRow>> PeopleAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The active departments of the companies.</summary>
    /// <param name="companyIds">The companies.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The departments.</returns>
    Task<IReadOnlyList<OrgChartDepartmentRow>> DepartmentsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);
}
