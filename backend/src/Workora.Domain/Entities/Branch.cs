using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a physical branch or office location under a company.
/// </summary>
public class Branch : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// The parent company navigation property.
    /// </summary>
    public Company Company { get; private set; } = null!;

    /// <summary>
    /// The name of the branch.
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// The unique branch code within the company.
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// The city or geographical location.
    /// </summary>
    public string Location { get; private set; } = null!;

    /// <summary>
    /// The physical address of the branch.
    /// </summary>
    public string? Address { get; private set; }

    /// <summary>
    /// The IANA timezone identifier (e.g. "UTC", "America/New_York", "Asia/Kolkata").
    /// </summary>
    public string Timezone { get; private set; } = "UTC";

    /// <summary>
    /// Indicates whether this branch serves as the company's head office.
    /// </summary>
    public bool IsHeadOffice { get; private set; }

    /// <summary>
    /// The Indian state or union territory the branch is in, as a two-letter code (for example MH).
    /// It decides the professional tax slabs payroll applies to the branch's employees.
    /// </summary>
    public string? State { get; private set; }

    /// <summary>The weekly-off policy the branch follows, or null for the company's weekly days off.</summary>
    public int? WeeklyOffPolicyId { get; private set; }

    /// <summary>The weekly-off policy.</summary>
    public WeeklyOffPolicy? WeeklyOffPolicy { get; private set; }

    /// <summary>Where the branch is, for the distance of web check-ins (FR-17.1).</summary>
    public decimal? Latitude { get; private set; }

    /// <summary>Where the branch is.</summary>
    public decimal? Longitude { get; private set; }

    /// <summary>When set, web check-ins and check-outs further than this many metres from the branch are refused.</summary>
    public int? GeofenceRadiusMeters { get; private set; }

    /// <summary>Sets or clears the branch's place and check-in radius. A radius needs a place.</summary>
    public void SetGeofence(decimal? latitude, decimal? longitude, int? radiusMeters)
    {
        var hasPlace = latitude.HasValue && longitude.HasValue;
        Latitude = hasPlace ? Math.Round(latitude!.Value, 8) : null;
        Longitude = hasPlace ? Math.Round(longitude!.Value, 8) : null;
        GeofenceRadiusMeters = hasPlace ? radiusMeters : null;
    }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Branch() { }

    /// <summary>
    /// Creates a new Branch instance.
    /// </summary>
    public static Branch Create(
        int companyId,
        string name,
        string code,
        string location,
        string? address = null,
        string timezone = "UTC",
        bool isHeadOffice = false,
        string? state = null)
    {
        return new Branch
        {
            CompanyId = companyId,
            Name = name,
            Code = code.ToUpperInvariant(),
            Location = location,
            Address = address,
            Timezone = string.IsNullOrWhiteSpace(timezone) ? "UTC" : timezone,
            IsHeadOffice = isHeadOffice,
            State = NormalizeState(state),
            IsActive = true
        };
    }

    /// <summary>
    /// Updates the branch details.
    /// </summary>
    public void Update(
        string name,
        string code,
        string location,
        string? address,
        string timezone,
        bool isHeadOffice,
        string? state = null)
    {
        Name = name;
        Code = code.ToUpperInvariant();
        Location = location;
        Address = address;
        Timezone = string.IsNullOrWhiteSpace(timezone) ? "UTC" : timezone;
        IsHeadOffice = isHeadOffice;
        State = NormalizeState(state);
    }

    /// <summary>
    /// Makes the branch follow a weekly-off policy, or the company's weekly days off when null.
    /// </summary>
    /// <param name="policyId">The policy.</param>
    public void AssignWeeklyOffPolicy(int? policyId)
    {
        WeeklyOffPolicyId = policyId;
    }

    private static string? NormalizeState(string? state) =>
        string.IsNullOrWhiteSpace(state) ? null : state.Trim().ToUpperInvariant();
}
