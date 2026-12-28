using Workora.Domain.Entities;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>One hand-over of an asset.</summary>
public record AssetAssignmentDto(Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName, DateOnly AssignedDate,
    DateOnly? ReturnedDate, string? Notes, string? ReturnCondition)
{
    /// <summary>Maps a hand-over loaded with its employee.</summary>
    public static AssetAssignmentDto From(AssetAssignment x) => new(x.Uuid, x.Employee?.Uuid ?? Guid.Empty, x.Employee?.EmployeeCode ?? string.Empty,
        NameOf(x.Employee), x.AssignedDate, x.ReturnedDate, x.Notes, x.ReturnCondition);

    internal static string NameOf(Employee? e) => e == null ? string.Empty : $"{e.FirstName} {e.LastName}".Trim();
}
