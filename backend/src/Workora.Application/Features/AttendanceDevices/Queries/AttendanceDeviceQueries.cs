using MediatR;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AttendanceDevices.Queries;

/// <summary>The active company's devices.</summary>
public sealed record GetAttendanceDevicesQuery : IRequest<ApiResponse<List<AttendanceDeviceDto>>>;

/// <summary>The active company's received punches, newest first.</summary>
public sealed record GetAttendancePunchesQuery(Guid? DeviceId = null, PunchOutcome? Outcome = null, DateOnly? Date = null, int PageNumber = 1,
    int PageSize = 20) : IRequest<ApiResponse<AttendancePunchPageDto>>;

/// <summary>A device checks its key and learns which company it serves and the server time.</summary>
public sealed record DeviceHelloQuery(string? Key) : IRequest<ApiResponse<DeviceHelloDto>>;
