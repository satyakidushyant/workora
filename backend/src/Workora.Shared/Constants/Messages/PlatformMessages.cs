namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for platform administration (organizations and plans).</summary>
public static class PlatformMessages
{
    public const string OrganizationNotFound = "Organization not found.";
    public const string OrganizationCodeAlreadyExists = "An organization with this code already exists.";
    public const string OrganizationRegistered = "Tenant organization registered successfully.";
    public const string OrganizationReactivated = "Organization reactivated successfully.";
    public const string OrganizationSuspended = "Organization suspended successfully.";
    public const string OrganizationUpdated = "Organization updated successfully.";
    public const string OrganizationRetrieved = "Organization details retrieved successfully.";
    public const string OrganizationsRetrieved = "Organizations retrieved successfully.";
    public const string SubscriptionPlanNotFound = "Subscription plan not found.";
    public const string SubscriptionPlanCreated = "Subscription plan created successfully.";
    public const string SubscriptionPlanUpdated = "Subscription plan updated successfully.";
    public const string SubscriptionPlanDeleted = "Subscription plan deleted successfully.";
    public const string SubscriptionPlansRetrieved = "Subscription plans retrieved successfully.";
    public const string SuperAdminMetricsRetrieved = "Global platform metrics retrieved successfully.";
    public const string PlanWithCodeAlreadyExistsFormat = "A plan with code {0} already exists.";
    public const string ThisPlanIsUsedByAt = "This plan is used by at least one organization and cannot be deleted. Deactivate it instead.";
    public const string UserWithOwnersEmailAlreadyExists = "A user with the owner's email already exists.";
    public const string TenantAdminRoleIsMissingRunDatabase = "The TenantAdmin role is missing. Run the database seeder.";
    public const string SuspendedByPlatformAdministrator = "Suspended by platform administrator.";
    public const string CancelledOrganizationCannotGetNewSubscription = "A cancelled organization cannot get a new subscription.";
    public const string SubscriptionUpdated = "Subscription updated.";
    public const string ModulesUpdated = "Modules updated.";
    public const string CancelledOrganizationCannotBeSuspended = "A cancelled organization cannot be suspended.";
    public const string CancelledOrganizationCannotBeReactivated = "A cancelled organization cannot be reactivated.";
    public const string UnknownAction = "Unknown action.";
    public const string OrganizationStatusIsNowFormat = "Organization status is now {0}.";
    public const string StatusMustBeActiveOrTrial = "Status must be Active or Trial.";
    public const string TrialNeedsEndDate = "A trial needs an end date.";
    public const string PlanNameIsRequired = "Plan name is required.";
    public const string PlanNameMustNotExceed100 = "Plan name must not exceed 100 characters.";
    public const string PriceCannotBeNegative = "Price cannot be negative.";
    public const string MaxEmployeesMustBeGreaterThan = "Max employees must be greater than zero.";
    public const string ValidSubscriptionPlanIDIsRequired = "Valid subscription plan ID is required.";
    public const string ValidOrganizationIDIsRequired = "Valid organization ID is required.";
    public const string OrganizationNameIsRequired = "Organization name is required.";
    public const string OrganizationNameMustNotExceed150 = "Organization name must not exceed 150 characters.";
    public const string OrganizationCodeIsRequired = "Organization code is required.";
    public const string OrganizationCodeMustNotExceed20 = "Organization code must not exceed 20 characters.";
    public const string OrganizationCodeMayContainOnlyLetters = "Organization code may contain only letters, digits, '-' and '_'.";
    public const string OrganizationEmailIsRequired = "Organization email is required.";
    public const string OrganizationEmailIsNotValid = "Organization email is not valid.";
    public const string OwnerEmailIsNotValid = "Owner email is not valid.";
    public const string FiscalYearStartMonthMustBe = "Fiscal year start month must be between 1 and 12.";
    public const string UnknownModuleCode = "Unknown module code.";
    public const string EachModuleMayAppearOnlyOnce = "Each module may appear only once.";
}
