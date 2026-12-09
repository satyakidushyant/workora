using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// One punch as a device or an upload sent it, kept as received (FR-17.2). Applied punches make up the employee's check-in and
/// check-out for <see cref="AttendanceDate"/>.
/// </summary>
public class AttendancePunch : TenantEntity, ICompanyScoped
{
    private AttendancePunch() { }

    /// <summary>The company the punch was sent for.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The device that sent it; none for an upload without a device.</summary>
    public int? DeviceId { get; private set; }

    /// <summary>The device that sent it.</summary>
    public AttendanceDevice? Device { get; private set; }

    /// <summary>The employee the code belongs to, when one does.</summary>
    public int? EmployeeId { get; private set; }

    /// <summary>The employee the code belongs to.</summary>
    public Employee? Employee { get; private set; }

    /// <summary>The employee code as sent.</summary>
    public string EmployeeCode { get; private set; } = null!;

    /// <summary>When the person punched (UTC, whole seconds).</summary>
    public DateTimeOffset PunchedAt { get; private set; }

    /// <summary>When Workora received it.</summary>
    public DateTimeOffset ReceivedAt { get; private set; }

    /// <summary>How it reached Workora.</summary>
    public PunchSource Source { get; private set; }

    /// <summary>What happened to it.</summary>
    public PunchOutcome Outcome { get; private set; }

    /// <summary>The attendance day it was counted in, when applied.</summary>
    public DateOnly? AttendanceDate { get; private set; }

    /// <summary>Records a received punch.</summary>
    public static AttendancePunch Create(int companyId, int? deviceId, int? employeeId, string employeeCode, DateTimeOffset punchedAt,
        DateTimeOffset receivedAt, PunchSource source, PunchOutcome outcome, DateOnly? attendanceDate) => new()
    {
        CompanyId = companyId,
        DeviceId = deviceId,
        EmployeeId = employeeId,
        EmployeeCode = employeeCode,
        PunchedAt = punchedAt.ToUniversalTime(),
        ReceivedAt = receivedAt.ToUniversalTime(),
        Source = source,
        Outcome = outcome,
        AttendanceDate = attendanceDate,
        IsActive = true
    };
}
