using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// The signed-in employee's own month summary.
/// </summary>
public record GetMyAttendanceSummaryQuery(int Year, int Month) : IRequest<ApiResponse<AttendanceSummaryDto>>;
