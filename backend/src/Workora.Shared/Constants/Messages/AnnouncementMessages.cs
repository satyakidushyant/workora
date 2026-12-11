namespace Workora.Shared.Constants.Messages;

/// <summary>Messages for company announcements.</summary>
public static class AnnouncementMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "Announcement not found.";
    public const string TitleRequired = "Give the announcement a title.";
    public const string TitleLengthFormat = "A title must be {0} to {1} characters.";
    public const string BodyRequired = "Write the announcement text.";
    public const string BodyTooLongFormat = "The announcement text can be at most {0} characters.";
    public const string StartsOnInvalidFormat = "Choose a start date between {0} and {1}.";
    public const string EndsOnInvalidFormat = "Choose an end date between {0} and {1}, or leave it empty.";
    public const string EndsBeforeStart = "The end date cannot be before the start date.";
    public const string BranchNotFound = "That branch is not in this company.";
    public const string Created = "Announcement posted.";
    public const string Updated = "Announcement updated.";
    public const string Deleted = "Announcement deleted.";

    /// <summary>Shown as the author when the person who posted it has no name on record.</summary>
    public const string UnknownAuthor = "Workora";
}
