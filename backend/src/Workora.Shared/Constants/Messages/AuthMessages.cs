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
}
