using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A customer organization (tenant). Root of data isolation; owns one or more companies (legal entities).
/// Shown as "Organization" in the API and UI.
/// </summary>
public class Tenant : AuditableEntity
{
    /// <summary>Gets the unique short code (e.g. ACME).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Gets the display name.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets the optional legal name of the group.</summary>
    public string? LegalName { get; private set; }

    /// <summary>Gets the primary contact email.</summary>
    public string PrimaryEmail { get; private set; } = null!;

    /// <summary>Gets the optional contact phone.</summary>
    public string? Phone { get; private set; }

    /// <summary>Gets the ISO country code.</summary>
    public string CountryCode { get; private set; } = "IN";

    /// <summary>Gets the default IANA time zone.</summary>
    public string TimeZone { get; private set; } = "Asia/Kolkata";

    /// <summary>Gets the lifecycle status.</summary>
    public TenantStatus Status { get; private set; } = TenantStatus.Provisioning;

    /// <summary>Gets the reason recorded when the tenant was suspended.</summary>
    public string? SuspendedReason { get; private set; }

    private readonly List<Company> _companies = new();

    /// <summary>Gets the companies owned by this tenant.</summary>
    public IReadOnlyCollection<Company> Companies => _companies.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Tenant() { }

    /// <summary>
    /// Creates a new tenant in the <see cref="TenantStatus.Provisioning"/> state.
    /// </summary>
    public static Tenant Create(string code, string name, string primaryEmail, string? phone = null, string? legalName = null)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Tenant code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tenant name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(primaryEmail)) throw new ArgumentException("Tenant email is required.", nameof(primaryEmail));

        return new Tenant
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            LegalName = legalName?.Trim(),
            PrimaryEmail = primaryEmail.Trim(),
            Phone = phone?.Trim(),
            Status = TenantStatus.Provisioning,
            IsActive = true
        };
    }

    /// <summary>Updates the organization profile.</summary>
    public void UpdateProfile(string name, string primaryEmail, string? phone, string? legalName)
    {
        Name = name.Trim();
        PrimaryEmail = primaryEmail.Trim();
        Phone = phone?.Trim();
        LegalName = legalName?.Trim();
    }

    /// <summary>Marks provisioning complete and starts the trial.</summary>
    public void StartTrial() => Status = TenantStatus.Trial;

    /// <summary>Activates the tenant (paid plan or reactivation).</summary>
    public void Activate()
    {
        Status = TenantStatus.Active;
        SuspendedReason = null;
        IsActive = true;
    }

    /// <summary>Marks the tenant as past due (renewal missed, inside the grace period).</summary>
    public void MarkPastDue() => Status = TenantStatus.PastDue;

    /// <summary>Marks the trial as expired: users can still sign in and read, but not write.</summary>
    public void Expire() => Status = TenantStatus.Expired;

    /// <summary>Suspends the tenant; users other than platform staff can no longer use it.</summary>
    public void Suspend(string? reason)
    {
        Status = TenantStatus.Suspended;
        SuspendedReason = reason;
        IsActive = false;
    }

    /// <summary>Cancels the tenant.</summary>
    public void Cancel()
    {
        Status = TenantStatus.Cancelled;
        IsActive = false;
    }

    /// <summary>
    /// Gets a value indicating whether tenant users may sign in.
    /// </summary>
    public bool AllowsSignIn => Status is TenantStatus.Trial or TenantStatus.Active or TenantStatus.PastDue or TenantStatus.Expired;
}
