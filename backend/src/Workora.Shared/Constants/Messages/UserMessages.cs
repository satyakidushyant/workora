namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for user.</summary>
public static class UserMessages
{
    public const string ContextUnavailable = "User context not available or unauthenticated.";
    public const string NotFound = "User not found or inactive.";
    public const string Unlocked = "Account unlocked. They can sign in again.";
    public const string PasswordLinkSent = "A link to set a new password was emailed to them. It works for 24 hours.";
    public const string PasswordLinkInactive = "This account is deactivated. Activate it before sending a password link.";
    public const string IdentityUnresolved = "User identity could not be resolved from token.";
    public const string EmailAlreadyExists = "A user with this email address already exists.";
    public const string EmployeeNotFound = "Choose an employee of this organization.";
    public const string EmployeeHasLeft = "This employee has left, so they cannot have a login.";
    public const string EmployeeAlreadyHasLogin = "This employee already has a login. Open it from their profile instead.";
    public const string PlatformUsersDoNotHaveCompany = "Platform users do not have company access.";
    public const string YouDoNotHaveAccessTo = "You do not have access to one of these companies.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string UserIDMustBeGreaterThan = "User ID must be greater than 0.";
    public const string NewPasswordIsRequired = "New password is required.";
    public const string NewPasswordMustBeAtLeast = "New password must be at least 8 characters long.";
    public const string RoleIDsListCannotBeNull = "Role IDs list cannot be null.";
    public const string EmailAddressIsRequired = "Email address is required.";
    public const string ValidEmailAddressIsRequired = "A valid email address is required.";
    public const string FirstNameIsRequired = "First name is required.";
    public const string FirstNameMustNotExceed100 = "First name must not exceed 100 characters.";
    public const string LastNameIsRequired = "Last name is required.";
    public const string LastNameMustNotExceed100 = "Last name must not exceed 100 characters.";
    public const string PasswordIsRequired = "Password is required.";
    public const string PasswordMustBeAtLeast8 = "Password must be at least 8 characters long.";
    public const string AtLeastOneCompanyIsRequired = "At least one company is required.";
    public const string DefaultCompanyMustBeOneOf = "The default company must be one of the selected companies.";
}
