using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// Query to get the caller's check-in / check-out status for today.
/// </summary>
public record GetTodayAttendanceStatusQuery : IRequest<ApiResponse<AttendanceRecordDto?>>;
