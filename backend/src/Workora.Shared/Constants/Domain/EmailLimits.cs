namespace Workora.Shared.Constants.Domain;

/// <summary>Lengths, tries and keys of the email outbox and company email settings.</summary>
public static class EmailLimits
{
    /// <summary>Longest address.</summary>
    public const int AddressMaxLength = 256;

    /// <summary>Longest sender or recipient name.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Longest subject of a sent email.</summary>
    public const int SubjectMaxLength = 300;

    /// <summary>Longest subject of a company's wording.</summary>
    public const int TemplateSubjectMaxLength = 200;

    /// <summary>Longest body of a company's wording.</summary>
    public const int TemplateBodyMaxLength = 5000;

    /// <summary>Longest stored error.</summary>
    public const int ErrorMaxLength = 500;

    /// <summary>Tries before an email is given up.</summary>
    public const int MaxAttempts = 5;

    /// <summary>Minutes to wait after the first, second, third and fourth failed try.</summary>
    public static readonly int[] RetryMinutes = { 1, 5, 15, 60 };

    /// <summary>Emails sent in one round of the background sender.</summary>
    public const int BatchSize = 50;

    /// <summary>Sent and failed emails are deleted after this many days.</summary>
    public const int KeepDays = 90;

    /// <summary>Largest page of the email log.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Company setting: the sender name.</summary>
    public const string FromNameKey = "email.fromName";

    /// <summary>Company setting: where replies go.</summary>
    public const string ReplyToKey = "email.replyTo";

    /// <summary>Group of the company email settings.</summary>
    public const string SettingsGroup = "Email";

    /// <summary>Sender name of platform emails.</summary>
    public const string PlatformFromName = "Workora";

    /// <summary>Configuration: how emails leave (<c>Log</c>, <c>Smtp</c> or <c>Pickup</c>).</summary>
    public const string DeliveryKey = "Email:Delivery";
}
