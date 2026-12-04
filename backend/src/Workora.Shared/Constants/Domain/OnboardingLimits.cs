namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the onboarding module.
/// </summary>
public static class OnboardingLimits
{
    /// <summary>Earliest due day of a checklist item, in days before joining.</summary>
    public const int DueDaysMin = -30;

    /// <summary>Latest due day of a checklist item, in days after joining.</summary>
    public const int DueDaysMax = 90;

    /// <summary>Largest document a joiner can hand in.</summary>
    public const long MaxDocumentBytes = 5 * 1024 * 1024;

    /// <summary>File types accepted for documents, by extension.</summary>
    public static readonly IReadOnlyDictionary<string, string> DocumentTypes = new Dictionary<string, string>
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };

    /// <summary>Storage folder for onboarding documents.</summary>
    public const string StorageModule = "onboarding-documents";
}
