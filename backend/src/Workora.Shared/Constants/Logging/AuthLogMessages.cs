namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for sign-in sessions (FR-03.6).</summary>
public static class AuthLogMessages
{
    /// <summary>A user signed out one of their own sessions.</summary>
    public const string SessionSignedOut = "User {UserId} signed out session {SessionId} ({Tokens} tokens revoked, current: {IsCurrent}) from {IpAddress}.";

    /// <summary>A user signed out all their sessions but the current one.</summary>
    public const string OtherSessionsSignedOut = "User {UserId} signed out {Sessions} other sessions ({Tokens} tokens revoked), keeping {SessionId}, from {IpAddress}.";
}
