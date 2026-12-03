using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// The signed-in employee's own attendance records in a date range (up to one year).
/// </summary>
public record GetMyAttendanceQuery(DateOnly StartDate, DateOnly EndDate) : IRequest<ApiResponse<IReadOnlyList<AttendanceRecordDto>>>;
