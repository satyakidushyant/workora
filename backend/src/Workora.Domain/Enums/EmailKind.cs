namespace Workora.Domain.Enums;

/// <summary>What an email is (<c>outbound_emails.kind</c>, <c>email_templates.kind</c>).</summary>
public enum EmailKind
{
    /// <summary>The link to reset a password; Workora's own wording.</summary>
    PasswordReset = 1,

    /// <summary>A welcome to a new account; Workora's own wording.</summary>
    Welcome = 2,

    /// <summary>A candidate's link to their offer letter; the company may change the wording.</summary>
    OfferLetter = 3,

    /// <summary>A notification also sent by email; the company may change the wording.</summary>
    Notification = 4,

    /// <summary>A test sent from the email settings.</summary>
    Test = 5,

    /// <summary>To a person whose account was locked after wrong passwords; Workora's own wording.</summary>
    AccountLocked = 6,

    /// <summary>A platform broadcast to an organization's TenantAdmins (FR-37.5); Workora's own wording.</summary>
    PlatformBroadcast = 7
}
