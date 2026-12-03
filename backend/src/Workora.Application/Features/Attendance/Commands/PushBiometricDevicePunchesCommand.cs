using FluentValidation;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// Command to ingest punch logs pushed from biometric hardware terminals.
/// </summary>
public record PushBiometricDevicePunchesCommand(List<BiometricPunchItemDto> Punches) : IRequest<ApiResponse<int>>;
