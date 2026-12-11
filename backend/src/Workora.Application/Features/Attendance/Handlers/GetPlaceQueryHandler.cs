using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>Looks up the street address for the check-in screen; a lookup that fails gives no address, never an error.</summary>
public sealed class GetPlaceQueryHandler : IRequestHandler<GetPlaceQuery, ApiResponse<PlaceDto>>
{
    private readonly IPlaceLookup _places;

    public GetPlaceQueryHandler(IPlaceLookup places) => _places = places;

    public async Task<ApiResponse<PlaceDto>> Handle(GetPlaceQuery request, CancellationToken cancellationToken)
    {
        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
            return ApiResponse<PlaceDto>.Fail(PunchCaptureMessages.PositionInvalid);
        var address = await _places.AddressAsync(request.Latitude, request.Longitude, cancellationToken);
        return ApiResponse<PlaceDto>.Success(new PlaceDto(address));
    }
}
