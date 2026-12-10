using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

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

    /// <summary>Gets when the tenant was cancelled; its data is purged <see cref="PurgeAfterDays"/> days later.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Gets when the tenant's data was purged. A purged tenant can never be reactivated.</summary>
    public DateTimeOffset? DataPurgedAt { get; private set; }

    /// <summary>
    /// Gets how many whole months of audit trail and sign-ins stay in the live log; older months are archived to files
    /// (<c>audit_archives</c>). Chosen by the organization owner within <see cref="AuditKeepMonthsMin"/> and <see cref="AuditKeepMonthsMax"/>.
    /// </summary>
    public int AuditKeepMonths { get; private set; } = AuditKeepMonthsDefault;

    /// <summary>The fewest months the live audit log keeps.</summary>
    public const int AuditKeepMonthsMin = 12;

    /// <summary>The most months the live audit log keeps (eight years).</summary>
    public const int AuditKeepMonthsMax = 96;

    /// <summary>The months kept until the owner chooses otherwise.</summary>
    public const int AuditKeepMonthsDefault = 24;

    /// <summary>Changes how many months the live audit log keeps.</summary>
    public void SetAuditKeepMonths(int months)
    {
        if (months is < AuditKeepMonthsMin or > AuditKeepMonthsMax) throw new ArgumentOutOfRangeException(nameof(months));
        AuditKeepMonths = months;
    }

    /// <summary>Days between cancellation and the data purge (MultiTenancy_Architecture.md §9.3).</summary>
    public const int PurgeAfterDays = 90;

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
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException(TenancyMessages.TenantCodeIsRequired, nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException(TenancyMessages.TenantNameIsRequired, nameof(name));
        if (string.IsNullOrWhiteSpace(primaryEmail)) throw new ArgumentException(TenancyMessages.TenantEmailIsRequired, nameof(primaryEmail));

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

    /// <summary>Sets the organization's country (ISO 3166 alpha-2) and IANA time zone.</summary>
    public void SetRegion(string countryCode, string timeZone)
    {
        CountryCode = countryCode.Trim().ToUpperInvariant();
        TimeZone = timeZone.Trim();
    }

    /// <summary>Marks provisioning complete and starts the trial.</summary>
    public void StartTrial() => Status = TenantStatus.Trial;

    /// <summary>Activates the tenant (paid plan or reactivation).</summary>
    public void Activate()
    {
        if (DataPurgedAt.HasValue)
        {
            throw new InvalidOperationException(TenancyMessages.PurgedOrganizationCannotBeReactivated);
        }

        Status = TenantStatus.Active;
        CancelledAt = null;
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
    /// <param name="at">When the tenant was cancelled (default: now).</param>
    public void Cancel(DateTimeOffset? at = null)
    {
        Status = TenantStatus.Cancelled;
        IsActive = false;
        CancelledAt ??= at ?? DateTimeOffset.UtcNow;
    }

    /// <summary>Gets the date from which the tenant's data may be purged, or <c>null</c> if it is not cancelled.</summary>
    public DateTimeOffset? PurgeDueAt =>
        Status == TenantStatus.Cancelled && CancelledAt.HasValue && !DataPurgedAt.HasValue
            ? CancelledAt.Value.AddDays(PurgeAfterDays)
            : null;

    /// <summary>
    /// Records that the tenant's data was purged and removes the contact details kept on the tenant row.
    /// The row itself stays as a platform record (code, name, dates).
    /// </summary>
    /// <param name="at">When the purge ran.</param>
    public void MarkPurged(DateTimeOffset at)
    {
        if (Status != TenantStatus.Cancelled)
        {
            throw new InvalidOperationException(TenancyMessages.OnlyCancelledOrganizationCanBePurged2);
        }

        DataPurgedAt = at;
        PrimaryEmail = $"purged-{Code.ToLowerInvariant()}@invalid.workora";
        Phone = null;
        LegalName = null;
        SuspendedReason = null;
    }

    /// <summary>
    /// Gets a value indicating whether tenant users may sign in.
    /// </summary>
    public bool AllowsSignIn => Status is TenantStatus.Trial or TenantStatus.Active or TenantStatus.PastDue or TenantStatus.Expired;
}
