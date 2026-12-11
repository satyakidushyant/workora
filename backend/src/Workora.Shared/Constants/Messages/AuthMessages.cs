namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for auth.</summary>
public static class AuthMessages
{
    public const string InvalidCredentials = "Invalid email or password.";
    public const string AccountLocked = "Account is temporarily locked.";
    public const string AccountDeactivated = "This account is deactivated. Ask your administrator to activate it.";
    public const string InvalidToken = "Invalid or expired token.";
    public const string IncorrectOldPassword = "Incorrect old password.";
    public const string UserIsNotAuthenticated = "User is not authenticated.";
    public const string EnterYourCurrentPassword = "Enter your current password.";
    public const string ChoosePasswordDifferentFromCurrentOne = "Choose a password different from the current one.";
    public const string PasswordMustContainAtLeastOne = "Password must contain at least one uppercase letter.";
    public const string PasswordMustContainAtLeastOneLowercaseLetter = "Password must contain at least one lowercase letter.";
    public const string PasswordMustContainAtLeastOneDigit = "Password must contain at least one digit.";
    public const string PasswordMustContainAtLeastOneSpecialCharacter = "Password must contain at least one special character.";
    public const string SessionNotFound = "Session not found.";
    public const string ChooseSession = "Choose a session.";
    public const string SessionSignedOut = "The session is signed out.";
    public const string OtherSessionsSignedOut = "Your other devices are signed out.";
    public const string UnknownDevice = "Unknown device";
    public const string WorkoraApp = "Workora app";

    /// <summary>A browser on a system, for example "Chrome on Windows". {0} = browser, {1} = system.</summary>
    public const string BrowserOnSystemFormat = "{0} on {1}";
}
