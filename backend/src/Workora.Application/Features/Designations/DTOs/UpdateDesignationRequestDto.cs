namespace Workora.Application.Features.Designations.DTOs;

/// <summary>
/// Request payload for updating a designation.
/// </summary>
public record UpdateDesignationRequestDto(
    Guid DepartmentId,
    string Title,
    int Level,
    string? Grade,
    string? Description);
