namespace Workora.Application.Features.Designations.DTOs;

/// <summary>
/// Request payload for creating a designation.
/// </summary>
public record CreateDesignationRequestDto(
    Guid DepartmentId,
    string Title,
    int Level,
    string? Grade,
    string? Description);
