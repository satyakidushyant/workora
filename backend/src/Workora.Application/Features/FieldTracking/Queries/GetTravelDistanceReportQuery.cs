using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Queries;

/// <summary>
/// Query to compute total kilometers traveled by employee in a period.
/// </summary>
public record GetTravelDistanceReportQuery(int EmployeeId, DateOnly FromDate, DateOnly ToDate) : IRequest<ApiResponse<TravelDistanceSummaryDto>>;
