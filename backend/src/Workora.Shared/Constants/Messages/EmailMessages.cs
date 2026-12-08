namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of email settings, wording and the email log.</summary>
public static class EmailMessages
{
    /// <summary>No active company.</summary>
    public const string NoCompany = "Choose a company first.";

    /// <summary>Settings saved.</summary>
    public const string SettingsSaved = "Email settings saved.";

    /// <summary>Sender name too long.</summary>
    public const string FromNameTooLong = "The sender name is too long.";

    /// <summary>Reply-to not an address.</summary>
    public const string ReplyToInvalid = "Enter a valid reply-to email address.";

    /// <summary>Test queued.</summary>
    public const string TestQueuedFormat = "A test email is on its way to {0}.";

    /// <summary>The caller has no address.</summary>
    public const string NoAddress = "Your account has no email address.";

    /// <summary>Wording saved.</summary>
    public const string TemplateSaved = "Email wording saved.";

    /// <summary>Wording reset.</summary>
    public const string TemplateReset = "Back to Workora's wording.";

    /// <summary>Kind not editable.</summary>
    public const string TemplateNotEditable = "The wording of this email cannot be changed.";

    /// <summary>Subject missing.</summary>
    public const string SubjectRequired = "Enter a subject.";

    /// <summary>Subject too long.</summary>
    public const string SubjectTooLong = "The subject must be at most 200 characters.";

    /// <summary>Body missing.</summary>
    public const string BodyRequired = "Enter the text of the email.";

    /// <summary>Body too long.</summary>
    public const string BodyTooLong = "The text must be at most 5000 characters.";

    /// <summary>Unknown placeholders.</summary>
    public const string UnknownPlaceholdersFormat = "These placeholders are not known for this email: {0}.";

    /// <summary>A required placeholder is missing.</summary>
    public const string LinkRequired = "The text must keep {{link}} so the recipient can open it.";

    /// <summary>Email not found.</summary>
    public const string NotFound = "Email not found.";

    /// <summary>Retried.</summary>
    public const string Retried = "The email will be sent again.";

    /// <summary>Cannot retry.</summary>
    public const string CannotRetry = "Only an email that failed can be sent again.";

    /// <summary>Bad page.</summary>
    public const string PageInvalid = "The page must be 1 or more and hold at most 100 emails.";

    /// <summary>Bad status.</summary>
    public const string StatusInvalid = "Choose a valid status.";

    /// <summary>Bad kind.</summary>
    public const string KindInvalid = "Choose a valid kind of email.";
}
