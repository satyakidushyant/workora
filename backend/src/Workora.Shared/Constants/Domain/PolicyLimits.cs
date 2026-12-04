namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the policies module.
/// </summary>
public static class PolicyLimits
{
    /// <summary>Largest attached file, in bytes.</summary>
    public const long MaxFileBytes = 10 * 1024 * 1024;

    /// <summary>Accepted extensions and the content type each is served with.</summary>
    public static readonly IReadOnlyDictionary<string, string> FileTypes = new Dictionary<string, string>
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    };

    /// <summary>Storage folder of the files.</summary>
    public const string StorageModule = "policies";

    /// <summary>Longest title.</summary>
    public const int TitleMax = 200;

    /// <summary>Longest summary.</summary>
    public const int SummaryMax = 1000;

    /// <summary>Longest policy text.</summary>
    public const int ContentMax = 100_000;

    /// <summary>Longest note on what changed in a version.</summary>
    public const int ChangeNoteMax = 1000;
}
