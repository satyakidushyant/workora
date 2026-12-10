namespace Workora.Shared.Constants.Messages;

/// <summary>Messages of support mode (FR-AC.5).</summary>
public static class SupportMessages
{
    public const string ReasonRequired = "Enter why you are opening this organization.";
    public const string ReasonTooShort = "The reason must be at least 5 characters.";
    public const string ReasonTooLong = "The reason must be at most 500 characters.";
    public const string ChangesNotAllowed = "Your account may not make changes in support mode. Open the organization view-only.";
    public const string HandoffReady = "Opening the organization.";
    public const string HandoffInvalid = "This support link has expired or was already used. Open the organization again from the admin app.";
    public const string CodeRequired = "The support code is missing.";
    public const string SessionStarted = "Support session started.";
}
