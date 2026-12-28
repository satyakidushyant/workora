using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.AttendanceDevices.DTOs;

/// <summary>A registered device, without its key.</summary>
public sealed record AttendanceDeviceDto(int Id, Guid Uuid, string Name, string? SerialNumber, Guid? BranchId, string? BranchName,
    string KeyPrefix, DateTimeOffset KeyIssuedAt, DateTimeOffset? LastSeenAt, DateTimeOffset? LastPunchAt, bool IsActive, DateTimeOffset CreatedAt)
{
    public static AttendanceDeviceDto From(AttendanceDevice d) => new(d.Id, d.Uuid, d.Name, d.SerialNumber, d.Branch?.Uuid, d.Branch?.Name,
        d.KeyPrefix, d.KeyIssuedAt, d.LastSeenAt, d.LastPunchAt, d.IsActive, d.CreatedAt);
}

/// <summary>A device with its new key, which is shown only this once.</summary>
public sealed record IssuedDeviceKeyDto(AttendanceDeviceDto Device, string Key);

/// <summary>One punch: whose and when.</summary>
public sealed record DevicePunchDto(string EmployeeCode, DateTimeOffset PunchedAt);

/// <summary>What happened to a batch of punches.</summary>
public sealed record PunchBatchResultDto(int Received, int Applied, int Duplicates, int UnknownEmployees, int NotEmployed, int OutOfRange,
    int DaysUpdated);

/// <summary>What a device learns when it connects.</summary>
public sealed record DeviceHelloDto(string Device, string Company, string? Branch, DateTimeOffset ServerTime);

/// <summary>A received punch in the log.</summary>
public sealed record AttendancePunchDto(int Id, string EmployeeCode, Guid? EmployeeId, string? EmployeeName, DateTimeOffset PunchedAt,
    DateTimeOffset ReceivedAt, PunchSource Source, PunchOutcome Outcome, DateOnly? AttendanceDate, int? DeviceId, string? DeviceName)
{
    public static AttendancePunchDto From(AttendancePunch p) => new(p.Id, p.EmployeeCode, p.Employee?.Uuid,
        p.Employee == null ? null : $"{p.Employee.FirstName} {p.Employee.LastName}".Trim(), p.PunchedAt, p.ReceivedAt, p.Source, p.Outcome,
        p.AttendanceDate, p.DeviceId, p.Device?.Name);
}

/// <summary>A page of the punch log.</summary>
public sealed record AttendancePunchPageDto(IReadOnlyList<AttendancePunchDto> Items, int TotalCount, int PageNumber, int PageSize);
