using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// Command to register the employee's check-out timestamp.
/// </summary>
public record CheckOutCommand(string? Remarks = null) : IRequest<ApiResponse<AttendanceRecordDto>>;
