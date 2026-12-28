namespace Workora.Application.Features.OrgChart.DTOs;

/// <summary>A company on the chart.</summary>
public sealed record OrgChartCompanyDto(Guid Id, string Name);

/// <summary>
/// A person on the chart. <c>ManagerId</c> is null at the top of a reporting line: no manager, a manager who has left or is outside the
/// chart, or a manager loop broken there. <c>TeamSize</c> counts everyone below; <c>Level</c> is 0 at the top.
/// </summary>
public sealed record OrgChartPersonDto(Guid Id, Guid CompanyId, string EmployeeCode, string FullName, string? Designation, Guid DepartmentId,
    string? DepartmentName, string? Branch, Guid? ManagerId, int DirectReports, int TeamSize, int Level);

/// <summary>
/// A department on the chart. <c>ParentId</c> is null at the top; <c>HeadEmployeeId</c> is null when there is no head on the chart.
/// <c>People</c> are its own; <c>Headcount</c> adds those of the departments below it.
/// </summary>
public sealed record OrgChartDepartmentDto(Guid Id, Guid CompanyId, string Code, string Name, Guid? ParentId, Guid? HeadEmployeeId, string? HeadName,
    int People, int Headcount, int Level);

/// <summary>The organization chart of the active company, or of every company when <c>AllCompanies</c>.</summary>
public sealed record OrgChartDto(bool AllCompanies, bool CanSeeAllCompanies, IReadOnlyList<OrgChartCompanyDto> Companies,
    IReadOnlyList<OrgChartPersonDto> People, IReadOnlyList<OrgChartDepartmentDto> Departments);
