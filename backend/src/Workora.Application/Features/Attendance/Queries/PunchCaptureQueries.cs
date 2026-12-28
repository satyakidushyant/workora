using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>What the signed-in employee's company asks for with a check-in, and their branch's place.</summary>
public sealed record GetCheckInOptionsQuery : IRequest<ApiResponse<CheckInOptionsDto>>;

/// <summary>The street address near the employee's position, shown on the check-in screen.</summary>
public sealed record GetPlaceQuery(decimal Latitude, decimal Longitude) : IRequest<ApiResponse<PlaceDto>>;

/// <summary>The selfie taken with a check-in (or, with <paramref name="CheckOut"/>, a check-out).</summary>
public sealed record GetAttendanceSelfieQuery(Guid RecordId, bool CheckOut) : IRequest<ApiResponse<AttendanceSelfieContent>>;
