namespace Workora.Shared.Constants.Logging;

/// <summary>Log messages for attendance devices.</summary>
public static class AttendanceDeviceLogMessages
{
    public const string KeyRejected = "Attendance device key rejected (lookup part {Prefix})";
    public const string DeviceRefused = "Attendance device {DeviceId} refused: {Reason}";
    public const string PunchesProcessed = "Company {CompanyId} got {Received} punch(es) from device {DeviceId}: {Applied} applied, {Duplicates} repeated, {Unknown} unknown employee, {NotEmployed} not employed, {OutOfRange} out of range";
}
