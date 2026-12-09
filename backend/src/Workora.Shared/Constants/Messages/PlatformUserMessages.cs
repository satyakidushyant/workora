namespace Workora.Shared.Constants.Messages;

/// <summary>Messages for Workora staff accounts (FR-04.9).</summary>
public static class PlatformUserMessages
{
    public const string Invited = "Invitation sent. They set their password from the link in the email, which works for 7 days.";
    public const string InvitationResent = "A new invitation was sent.";
    public const string RoleChanged = "Role changed. They are signed out everywhere and get the new role at their next sign-in.";
    public const string Deactivated = "Account deactivated. They are signed out everywhere and can no longer sign in.";
    public const string Activated = "Account activated. They can sign in again.";
    public const string NotFound = "Workora staff account not found.";
    public const string EmailTaken = "Someone already has an account with this email, in Workora or in an organization.";
    public const string EmailRequired = "Enter an email address.";
    public const string EmailInvalid = "Enter a valid email address.";
    public const string FirstNameRequired = "Enter the first name.";
    public const string LastNameRequired = "Enter the last name.";
    public const string NameTooLong = "A name can be at most 100 characters.";
    public const string RoleInvalid = "Choose SuperAdmin, PlatformSupport or PlatformBilling.";
    public const string NotYourself = "You cannot change your own role or deactivate your own account. Ask another SuperAdmin.";
    public const string LastSuperAdmin = "This is the only active SuperAdmin. Make someone else a SuperAdmin first.";
    public const string AlreadyInRole = "They already have this role.";
    public const string AlreadyActive = "This account is already active.";
    public const string AlreadyInactive = "This account is already deactivated.";
    public const string InactiveCannotBeInvited = "Activate the account before sending a new invitation.";
    public const string SearchTooLong = "Search text can be at most 100 characters.";
}
