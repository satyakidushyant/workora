using Workora.Application.Features.Designations.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Departments.DTOs;

/// <summary>
/// Data transfer object representing department details including designations and sub-departments.
/// <c>Id</c>, <c>CompanyId</c> and <c>ParentDepartmentId</c> are uuids (FR-AC.17).
/// </summary>
public record DepartmentDetailDto(
    Guid Id,
    Guid CompanyId,
    string? CompanyName,
    string Code,
    string Name,
    int? HeadEmployeeId,
    Guid? ParentDepartmentId,
    string? ParentDepartmentName,
    IReadOnlyList<DesignationDto> Designations,
    IReadOnlyList<DepartmentDto> SubDepartments,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps a department loaded with its company, parent, sub-departments and designations.</summary>
    /// <param name="d">The department.</param>
    /// <returns>The DTO.</returns>
    public static DepartmentDetailDto From(Department d) => new(d.Uuid, d.Company.Uuid, d.Company.Name, d.Code, d.Name, d.HeadEmployeeId,
        d.ParentDepartment?.Uuid, d.ParentDepartment?.Name,
        d.Designations.Select(x => DesignationDto.From(x, d)).ToList(),
        d.SubDepartments.Select(s => DepartmentDto.From(s, d.Company, d)).ToList(),
        d.IsActive, d.CreatedAt);
}
