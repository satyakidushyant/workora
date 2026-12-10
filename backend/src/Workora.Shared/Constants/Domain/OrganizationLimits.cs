namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of an organization's profile (FR-02.4). They match the tenants columns.</summary>
public static class OrganizationLimits
{
    /// <summary>Longest organization name.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Longest legal name.</summary>
    public const int LegalNameMaxLength = 200;

    /// <summary>Longest primary email.</summary>
    public const int EmailMaxLength = 150;

    /// <summary>Longest phone number.</summary>
    public const int PhoneMaxLength = 30;

    /// <summary>Longest time zone id.</summary>
    public const int TimeZoneMaxLength = 64;

    /// <summary>A two-letter ISO 3166 country code.</summary>
    public const string CountryCodePattern = "^[A-Za-z]{2}$";

    /// <summary>Shortest reason for suspending or cancelling an organization.</summary>
    public const int StatusReasonMinLength = 5;

    /// <summary>Longest reason for suspending or cancelling an organization.</summary>
    public const int StatusReasonMaxLength = 500;
}
