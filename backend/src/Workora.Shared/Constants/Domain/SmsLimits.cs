namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of text messages (FR-37.2).</summary>
public static class SmsLimits
{
    /// <summary>Longest mobile number kept, in international form (+ and up to 15 digits).</summary>
    public const int NumberMaxLength = 16;

    /// <summary>Fewest digits of a mobile number in international form.</summary>
    public const int NumberMinDigits = 8;

    /// <summary>Most digits of a mobile number in international form.</summary>
    public const int NumberMaxDigits = 15;

    /// <summary>Country code put before a 10-digit local mobile number.</summary>
    public const string DefaultCountryCode = "91";

    /// <summary>Digits of a local mobile number that gets the default country code.</summary>
    public const int LocalDigits = 10;

    /// <summary>Longest text sent: two standard SMS parts.</summary>
    public const int BodyMaxLength = 306;

    /// <summary>Longest label kept for the log (the notification's title).</summary>
    public const int TitleMaxLength = 150;

    /// <summary>Longest recipient name kept.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Longest error kept from a failed attempt.</summary>
    public const int ErrorMaxLength = 500;

    /// <summary>Attempts before a text is given up.</summary>
    public const int MaxAttempts = 5;

    /// <summary>Minutes to wait after each failed attempt.</summary>
    public static readonly int[] RetryMinutes = { 1, 5, 15, 60 };

    /// <summary>Texts sent in one round of the sender.</summary>
    public const int BatchSize = 50;

    /// <summary>Days sent and failed texts stay in the log.</summary>
    public const int KeepDays = 90;

    /// <summary>Largest page of the log.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Longest search term of the log.</summary>
    public const int SearchMaxLength = 100;
}
