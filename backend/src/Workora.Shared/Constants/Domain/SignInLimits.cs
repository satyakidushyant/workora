namespace Workora.Shared.Constants.Domain;

/// <summary>When an account locks after wrong passwords, and how alerts about it read.</summary>
public static class SignInLimits
{
    /// <summary>Wrong passwords in a row that lock the account.</summary>
    public const int MaxFailedAttempts = 5;

    /// <summary>How long a locked account stays locked.</summary>
    public const int LockoutMinutes = 15;

    /// <summary>Longest browser description kept in an alert.</summary>
    public const int BrowserMaxLength = 120;

    /// <summary>How a lock's end is written in alerts.</summary>
    public const string UntilFormat = "d MMM yyyy, HH:mm 'UTC'";

    /// <summary>Where a person who forgot their password starts again.</summary>
    public const string ForgotPasswordPath = "/forgot-password";
}
