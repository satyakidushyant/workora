using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Handlers;

/// <summary>
/// Handler for <see cref="GetTravelDistanceReportQuery"/>.
/// </summary>
public class GetTravelDistanceReportQueryHandler : IRequestHandler<GetTravelDistanceReportQuery, ApiResponse<TravelDistanceSummaryDto>>
{
    private readonly IFieldVisitRepository _fieldVisitRepository;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetTravelDistanceReportQueryHandler(IFieldVisitRepository fieldVisitRepository)
    {
        _fieldVisitRepository = fieldVisitRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TravelDistanceSummaryDto>> Handle(GetTravelDistanceReportQuery request, CancellationToken cancellationToken)
    {
        var visits = await _fieldVisitRepository.GetVisitsByEmployeeAsync(request.EmployeeId, request.FromDate, request.ToDate, cancellationToken);
        var totalKm = visits.Sum(x => x.DistanceTraveledKm);
        var summary = new TravelDistanceSummaryDto(request.EmployeeId, totalKm, visits.Count);
        return ApiResponse<TravelDistanceSummaryDto>.Success(summary);
    }
}
