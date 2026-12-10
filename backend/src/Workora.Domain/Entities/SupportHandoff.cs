using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A one-time code that moves a Workora staff member from the admin app into the organization portal in support mode
/// (FR-AC.5). Only the code's hash is stored; it works once and for <c>SupportLimits.HandoffLifetime</c>.
/// Platform data: it names the organization by uuid and has no tenant column.
/// </summary>
public class SupportHandoff : BaseEntity
{
    /// <summary>Gets the staff member's user id.</summary>
    public int UserId { get; private set; }

    /// <summary>Gets the organization to open.</summary>
    public Guid TenantUuid { get; private set; }

    /// <summary>Gets the SHA-256 hash of the code.</summary>
    public string CodeHash { get; private set; } = null!;

    /// <summary>Gets why the organization is opened; sent with every request of the session.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets whether the session may make changes.</summary>
    public bool AllowChanges { get; private set; }

    /// <summary>Gets when the code was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets when the code stops working.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Gets when the code was used, if it was.</summary>
    public DateTimeOffset? RedeemedAt { get; private set; }

    private SupportHandoff() { } // For EF Core

    /// <summary>Makes a hand-over code record.</summary>
    public static SupportHandoff Create(int userId, Guid tenantUuid, string codeHash, string reason, bool allowChanges, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        UserId = userId,
        TenantUuid = tenantUuid,
        CodeHash = codeHash,
        Reason = reason.Trim(),
        AllowChanges = allowChanges,
        CreatedAt = now,
        ExpiresAt = now + lifetime,
    };
}
