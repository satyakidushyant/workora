namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of company announcements.</summary>
public static class AnnouncementLimits
{
    /// <summary>Shortest title.</summary>
    public const int TitleMinLength = 2;

    /// <summary>Longest title.</summary>
    public const int TitleMaxLength = 150;

    /// <summary>Longest text (plain text).</summary>
    public const int BodyMaxLength = 2000;

    /// <summary>Longest stored author name.</summary>
    public const int AuthorNameMaxLength = 150;

    /// <summary>Earliest year a start or end date may be in.</summary>
    public const int MinYear = 2000;

    /// <summary>Latest year a start or end date may be in.</summary>
    public const int MaxYear = 2100;

    /// <summary>Most current announcements shown to one person.</summary>
    public const int MaxCurrent = 10;
}
