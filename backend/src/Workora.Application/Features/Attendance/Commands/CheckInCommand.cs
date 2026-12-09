using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>The signed-in employee checks in, with the browser's location and a selfie when the company asks for them (FR-17.1).</summary>
public record CheckInCommand(string? Remarks = null, PunchLocation? Location = null, UploadedFile? Selfie = null) : IRequest<ApiResponse<AttendanceRecordDto>>;
