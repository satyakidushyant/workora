using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A biometric, RFID or face device that sends punches for one company (FR-17.7). It authenticates with its own key; only the
/// key's lookup part and a hash of the whole key are stored.
/// </summary>
public class AttendanceDevice : TenantAuditableEntity, ICompanyScoped
{
    private AttendanceDevice() { }

    /// <summary>The company whose employees punch on the device.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The branch the device stands in, if given.</summary>
    public int? BranchId { get; private set; }

    /// <summary>The branch the device stands in.</summary>
    public Branch? Branch { get; private set; }

    /// <summary>A name HR recognises, such as "Main gate".</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The maker's serial number, if given.</summary>
    public string? SerialNumber { get; private set; }

    /// <summary>The lookup part of the device key (shown to HR to tell keys apart).</summary>
    public string KeyPrefix { get; private set; } = null!;

    /// <summary>SHA-256 of the whole key, hex.</summary>
    public string KeyHash { get; private set; } = null!;

    /// <summary>When the current key was issued.</summary>
    public DateTimeOffset KeyIssuedAt { get; private set; }

    /// <summary>When the device last connected.</summary>
    public DateTimeOffset? LastSeenAt { get; private set; }

    /// <summary>The newest punch the device has sent.</summary>
    public DateTimeOffset? LastPunchAt { get; private set; }

    /// <summary>Registers a device with its first key.</summary>
    public static AttendanceDevice Create(int companyId, int? branchId, string name, string? serialNumber, string keyPrefix, string keyHash,
        DateTimeOffset now) => new()
    {
        CompanyId = companyId,
        BranchId = branchId,
        Name = name,
        SerialNumber = serialNumber,
        KeyPrefix = keyPrefix,
        KeyHash = keyHash,
        KeyIssuedAt = now,
        IsActive = true
    };

    /// <summary>Changes the name, serial number and branch.</summary>
    public void Update(int? branchId, string name, string? serialNumber)
    {
        BranchId = branchId;
        Name = name;
        SerialNumber = serialNumber;
    }

    /// <summary>Replaces the key; the old one stops working.</summary>
    public void RotateKey(string keyPrefix, string keyHash, DateTimeOffset now)
    {
        KeyPrefix = keyPrefix;
        KeyHash = keyHash;
        KeyIssuedAt = now;
    }

    /// <summary>Notes a connection and the newest punch it brought.</summary>
    public void Seen(DateTimeOffset now, DateTimeOffset? newestPunch)
    {
        LastSeenAt = now;
        if (newestPunch.HasValue && (LastPunchAt == null || newestPunch > LastPunchAt))
        {
            LastPunchAt = newestPunch;
        }
    }

    /// <summary>Turns the device on or off; an off device cannot send punches.</summary>
    public void SetActive(bool active) => IsActive = active;
}
