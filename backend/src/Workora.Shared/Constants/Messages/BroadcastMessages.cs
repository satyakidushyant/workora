namespace Workora.Shared.Constants.Messages;

/// <summary>Texts of platform broadcasts (FR-37.5).</summary>
public static class BroadcastMessages
{
    public const string TitleRequired = "Enter a title.";
    public const string TitleTooLong = "The title can be at most 150 characters.";
    public const string MessageRequired = "Enter the message.";
    public const string MessageTooLong = "The message can be at most 1000 characters.";
    public const string KindInvalid = "Choose what kind of notice this is.";
    public const string ChooseOrganizations = "Choose at least one organization, or send to all.";
    public const string TooManyOrganizations = "Choose at most 500 organizations, or send to all.";
    public const string PageInvalid = "The page must be 1 or more and hold at most 50 broadcasts.";
    public const string LeaveSupportMode = "Leave support mode to send a broadcast.";
    public const string UnknownOrganizations = "Some of the chosen organizations are not on Workora any more. Choose again.";
    public const string NoAdmins = "None of the chosen organizations has an active TenantAdmin with a sign-in.";
    public const string SentFormat = "Sent to {0} admins in {1} organizations.";
    public const string RemovedOrganization = "Removed organization";
    public const string Loaded = "Broadcasts loaded.";
}

