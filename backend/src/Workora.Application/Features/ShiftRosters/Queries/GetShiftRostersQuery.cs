using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Queries;

/// <summary>The active company's rosters, by name.</summary>
public record GetShiftRostersQuery : IRequest<ApiResponse<List<ShiftRosterDto>>>;
