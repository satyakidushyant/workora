namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for tenancy.</summary>
public static class TenancyMessages
{
    public const string ThisFeatureIsNotIncludedIn = "This feature is not included in your organization's plan.";
    public const string YourSessionHasExpiredPleaseSign = "Your session has expired. Please sign in again.";
    public const string YourOrganizationWasNotFound = "Your organization was not found.";
    public const string YouNoLongerHaveAccessTo = "You no longer have access to this company. Please sign in again.";
    public const string YourOrganizationsAccountIsSuspendedPlease = "Your organization's account is suspended. Please contact support.";
    public const string YourOrganizationsSubscriptionHasExpiredData = "Your organization's subscription has expired. Data is read-only until the plan is renewed.";
    public const string YourSessionHasEndedPleaseSign = "Your session has ended. Please sign in again.";
    public const string YourAccessHasChangedPleaseRefresh = "Your access has changed. Please refresh your session.";
    public const string YouAreNotAllowedToOpen = "You are not allowed to open an organization in support mode.";
    public const string HeaderIsRequiredInSupportModeFormat = "The {0} header is required in support mode.";
    public const string CompanyNotFoundInThisOrganization = "Company not found in this organization.";
    public const string SaveCompanyBeforeSeedingItsMasters = "Save the company before seeding its masters.";
    public const string IsSystemRoleAndCannotBeFormat = "'{0}' is a system role and cannot be changed. Clone it to make your own version.";
    public const string PlatformPermissionsCannotBeGrantedToFormat = "Platform permissions cannot be granted to this role: {0}.";
    public const string RoleCannotBeGivenToThisFormat = "The role '{0}' cannot be given to this user.";
    public const string OnlyOwnerChangesOwnerRole = "Only the organization owner can give or take away the owner role.";
    public const string PlatformUsersDoNotHaveActive = "Platform users do not have an active company. Use support mode instead.";
    public const string YouDoNotHaveAccessTo = "You do not have access to this company.";
    public const string YourOrganizationsAccountHasBeenCancelled = "Your organization's account has been cancelled.";
    public const string YourOrganizationsAccountIsNotActive = "Your organization's account is not active yet.";
    public const string OrganizationMustKeepAtLeastOne = "An organization must keep at least one active TenantAdmin.";
    public const string NoOrganizationIsSelected = "No organization is selected.";
    public const string ExportingOrganizationDataInSupportMode = "Exporting organization data in support mode requires the sensitive-data permission.";
    public const string OnlyCancelledOrganizationCanBePurged = "Only a cancelled organization can be purged. Cancel it first.";
    public const string ThisOrganizationsDataWasAlreadyPurged = "This organization's data was already purged.";
    public const string ConfirmationCodeDoesNotMatchOrganization = "The confirmation code does not match the organization code.";
    public const string OrganizationDataPurgedFormat = "Organization {0} data purged.";
    public const string OrganizationUpdated = "Organization updated.";
    public const string TenantIdentifierMustBePositiveValue = "Tenant identifier must be a positive value.";
    public const string EntityCannotBeMovedToAnother = "An entity cannot be moved to another tenant.";
    public const string TenantCodeIsRequired = "Tenant code is required.";
    public const string TenantNameIsRequired = "Tenant name is required.";
    public const string TenantEmailIsRequired = "Tenant email is required.";
    public const string PurgedOrganizationCannotBeReactivated = "A purged organization cannot be reactivated.";
    public const string OnlyCancelledOrganizationCanBePurged2 = "Only a cancelled organization can be purged.";
    public const string EndDateCannotBeBeforeStart = "The end date cannot be before the start date.";
    public const string CacheKeyIsTenantKeyButFormat = "Cache key '{0}' is a tenant key but no tenant is in scope. Use a '{1}' key for platform data.";
    public const string HasNoPropertyFormat = "{0} has no property {1}.";
    public const string SupportModeIsReadOnlyAsk = "Support mode is read-only. Ask for write access to change this organization's data.";
    public const string NoOrganizationWasSelectedForThisFormat = "No organization was selected for this {0} record.";
    public const string ThisRecordBelongsToAnotherOrganizationFormat = "This {0} record belongs to another organization.";
    public const string YourPlanAllowsActiveEmployeesYouFormat = "Your plan allows {0} active employees. You have {1}, so {2} more cannot be added.";
    public const string YourPlanAllowsCompaniesAndYouFormat = "Your plan allows {0} companies and you already have {1}.";
    public const string TenantDoesNotExistFormat = "Tenant {0} does not exist.";
    public const string PasswordHashesRefreshTokensAndPassword = "Password hashes, refresh tokens and password reset tokens. Document files stay in storage; documents.csv lists their links.";
    public const string TenantIsNotCancelledAndCannotFormat = "Tenant {0} is not cancelled and cannot be purged.";
    public const string RequiredForeignKeysFormCycleThroughFormat = "Required foreign keys form a cycle through '{0}'.";
}
