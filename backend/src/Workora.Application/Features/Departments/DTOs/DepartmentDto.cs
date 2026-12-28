using Workora.Application.Common.Identifiers;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Departments.DTOs;

/// <summary>
/// Data transfer object representing a department summary.
/// <c>Id</c>, <c>CompanyId</c> and <c>ParentDepartmentId</c> are uuids (FR-AC.17).
/// </summary>
public record DepartmentDto(
    Guid Id,
    Guid CompanyId,
    string? CompanyName,
    string Code,
    string Name,
    Guid? HeadEmployeeId,
    Guid? ParentDepartmentId,
    string? ParentDepartmentName,
    int DesignationsCount,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps a department loaded with its company, parent and designations.</summary>
    /// <param name="d">The department.</param>
    /// <param name="heads">The uuids of the department heads, by employee key.</param>
    /// <returns>The DTO.</returns>
    public static DepartmentDto From(Department d, IReadOnlyDictionary<int, Guid> heads) => From(d, d.Company, d.ParentDepartment, heads);

    /// <summary>Maps a department whose company and parent are already known (a sub-department of a loaded department).</summary>
    /// <param name="d">The department.</param>
    /// <param name="company">Its company.</param>
    /// <param name="parent">Its parent, or null.</param>
    /// <param name="heads">The uuids of the department heads, by employee key.</param>
    /// <returns>The DTO.</returns>
    public static DepartmentDto From(Department d, Company company, Department? parent, IReadOnlyDictionary<int, Guid> heads) => new(d.Uuid, company.Uuid, company.Name, d.Code, d.Name,
        heads.Of(d.HeadEmployeeId), parent?.Uuid, parent?.Name, d.Designations.Count, d.IsActive, d.CreatedAt);
}
