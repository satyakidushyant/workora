using MediatR;
using Workora.Application.Features.Branches.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Commands;

/// <summary>
/// Command to update an existing branch.
/// </summary>
public record UpdateBranchCommand(
    Guid Id,
    string Name,
    string Code,
    string Location,
    string? Address,
    string Timezone,
    bool IsHeadOffice,
    string? State = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    int? GeofenceRadiusMeters = null) : IRequest<ApiResponse<BranchDto>>;
