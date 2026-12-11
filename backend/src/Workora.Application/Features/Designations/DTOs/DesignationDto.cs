using Workora.Domain.Entities;

namespace Workora.Application.Features.Designations.DTOs;

/// <summary>
/// Data transfer object representing a designation summary.
/// </summary>
public record DesignationDto(
    Guid Id,
    Guid DepartmentId,
    string? DepartmentName,
    string Title,
    int Level,
    string? Grade,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps a designation loaded with its department.</summary>
    /// <param name="d">The designation.</param>
    /// <returns>The DTO.</returns>
    public static DesignationDto From(Designation d) => From(d, d.Department);

    /// <summary>Maps a designation whose department is already known.</summary>
    /// <param name="d">The designation.</param>
    /// <param name="department">Its department.</param>
    /// <returns>The DTO.</returns>
    public static DesignationDto From(Designation d, Department department) => new(d.Uuid, department.Uuid, department.Name, d.Title, d.Level,
        d.Grade, d.Description, d.IsActive, d.CreatedAt);
}
