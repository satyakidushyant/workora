using MediatR;
using Workora.Application.Features.Designations.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Commands;

/// <summary>
/// Command to create a new designation / job title.
/// </summary>
public record CreateDesignationCommand(
    Guid DepartmentId,
    string Title,
    int Level,
    string? Grade,
    string? Description) : IRequest<ApiResponse<DesignationDto>>;
