namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the documents module.
/// </summary>
public static class DocumentLimits
{
    /// <summary>Largest file, in bytes.</summary>
    public const long MaxFileBytes = 10 * 1024 * 1024;

    /// <summary>Accepted extensions and the content type each is served with.</summary>
    public static readonly IReadOnlyDictionary<string, string> FileTypes = new Dictionary<string, string>
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    };

    /// <summary>Storage folder of the files.</summary>
    public const string StorageModule = "documents";

    /// <summary>A document expiring within this many days counts as expiring soon (FR-34.2).</summary>
    public const int ExpiringWithinDays = 30;

    /// <summary>Longest title.</summary>
    public const int TitleMax = 200;

    /// <summary>Longest reason for sending a document back.</summary>
    public const int ReasonMax = 500;
}
