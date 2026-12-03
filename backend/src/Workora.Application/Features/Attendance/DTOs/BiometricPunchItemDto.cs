using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// DTO representing a raw punch record from a hardware biometric machine.
/// </summary>
public record BiometricPunchItemDto(
    string EmployeeCode,
    DateTimeOffset PunchTimestamp,
    string PunchType,
    string? DeviceId);
