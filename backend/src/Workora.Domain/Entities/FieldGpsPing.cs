using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A location sent by an employee's phone while they work in the field.
/// </summary>
public class FieldGpsPing : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company the ping belongs to (the employee's).</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee whose phone sent it.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Gets the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Gets the latitude.</summary>
    public decimal Latitude { get; private set; }

    /// <summary>Gets the longitude.</summary>
    public decimal Longitude { get; private set; }

    /// <summary>Gets when the phone took the location.</summary>
    public DateTimeOffset RecordedAt { get; private set; }

    /// <summary>Gets the accuracy radius in metres the phone reported (0 when unknown).</summary>
    public decimal AccuracyMeters { get; private set; }

    /// <summary>Gets the phone's battery level, when it reported one.</summary>
    public int? BatteryPercentage { get; private set; }

    private FieldGpsPing() { } // EF Core

    /// <summary>Creates a ping.</summary>
    public static FieldGpsPing Create(int companyId, int employeeId, decimal latitude, decimal longitude, DateTimeOffset recordedAt,
        decimal accuracyMeters, int? batteryPercentage) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        Latitude = latitude,
        Longitude = longitude,
        RecordedAt = recordedAt,
        AccuracyMeters = accuracyMeters,
        BatteryPercentage = batteryPercentage,
    };
}
