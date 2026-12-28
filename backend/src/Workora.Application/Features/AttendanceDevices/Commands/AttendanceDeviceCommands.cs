using MediatR;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AttendanceDevices.Commands;

/// <summary>Registers a device for the active company and issues its key.</summary>
public sealed record RegisterAttendanceDeviceCommand(string Name, string? SerialNumber, Guid? BranchId) : IRequest<ApiResponse<IssuedDeviceKeyDto>>;

/// <summary>Changes a device's name, serial number and branch.</summary>
public sealed record UpdateAttendanceDeviceCommand(Guid Id, string Name, string? SerialNumber, Guid? BranchId) : IRequest<ApiResponse<AttendanceDeviceDto>>;

/// <summary>Issues a new key for a device; the old one stops working.</summary>
public sealed record RotateDeviceKeyCommand(Guid Id) : IRequest<ApiResponse<IssuedDeviceKeyDto>>;

/// <summary>Turns a device on or off.</summary>
public sealed record SetDeviceActiveCommand(Guid Id, bool Active) : IRequest<ApiResponse<AttendanceDeviceDto>>;

/// <summary>HR uploads punches, for example from a device's export file, optionally naming the device they came from.</summary>
public sealed record UploadPunchesCommand(Guid? DeviceId, List<DevicePunchDto> Punches) : IRequest<ApiResponse<PunchBatchResultDto>>;

/// <summary>A device sends punches with its key.</summary>
public sealed record ReceiveDevicePunchesCommand(string? Key, List<DevicePunchDto> Punches) : IRequest<ApiResponse<PunchBatchResultDto>>;
