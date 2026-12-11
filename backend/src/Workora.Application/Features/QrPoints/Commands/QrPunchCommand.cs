using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Commands;

/// <summary>
/// The signed-in employee scanned a gate screen's code: checks them in, or out on a later scan, with the browser's location and a
/// selfie when the company asks for them (FR-17.6).
/// </summary>
/// <param name="Code">The scanned code.</param>
/// <param name="Location">The browser's location, if sent.</param>
/// <param name="Selfie">The selfie, if sent.</param>
public sealed record QrPunchCommand(string Code, PunchLocation? Location = null, UploadedFile? Selfie = null) : IRequest<ApiResponse<QrPunchResultDto>>;
