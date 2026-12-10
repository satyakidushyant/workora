namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of a company's profile.</summary>
public static class CompanyLimits
{
    /// <summary>Largest logo file, in bytes.</summary>
    public const long MaxLogoBytes = 1024 * 1024;

    /// <summary>Storage folder of the logos.</summary>
    public const string LogoStorageModule = "company-logos";

    /// <summary>Content id of the logo inside an email.</summary>
    public const string LogoContentId = "company-logo";
}
