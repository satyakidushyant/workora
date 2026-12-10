namespace Workora.Shared.Constants.Errors;

/// <summary>
/// Error codes returned for tenancy failures. See MultiTenancy_Architecture.md §13.
/// </summary>
public static class TenancyErrorCodes
{
    public const string TenantNotFound = "TENANT_NOT_FOUND";
    public const string TenantSuspended = "TENANT_SUSPENDED";
    public const string TenantCancelled = "TENANT_CANCELLED";
    public const string TenantDataPurged = "TENANT_DATA_PURGED";
    public const string CompanyAccessDenied = "COMPANY_ACCESS_DENIED";
    public const string SupportModeReadOnly = "SUPPORT_MODE_READ_ONLY";
    public const string TenantContextMissing = "TENANT_CONTEXT_MISSING";
    public const string SensitiveDataRestricted = "SENSITIVE_DATA_RESTRICTED";
    public const string CrossTenantWrite = "CROSS_TENANT_WRITE";
    public const string SessionUpgradeRequired = "SESSION_UPGRADE_REQUIRED";
    public const string PermissionNotAssignable = "PERMISSION_NOT_ASSIGNABLE";
    public const string RoleNotEditable = "ROLE_NOT_EDITABLE";
    public const string RoleNotAssignable = "ROLE_NOT_ASSIGNABLE";
    public const string LastTenantAdmin = "LAST_TENANT_ADMIN";

    /// <summary>Only the owner (TenantAdmin) or platform support may give or take away the TenantAdmin role.</summary>
    public const string OwnerRoleOwnerOnly = "OWNER_ROLE_OWNER_ONLY";

    /// <summary>The trial expired or the grace period is over: the organization is read-only (402).</summary>
    public const string SubscriptionExpired = "SUBSCRIPTION_EXPIRED";

    /// <summary>The module is not in the organization's plan (403).</summary>
    public const string ModuleNotLicensed = "MODULE_NOT_LICENSED";

    /// <summary>Active employees would exceed the plan's seat limit (422).</summary>
    public const string PlanSeatCapExceeded = "PLAN_SEAT_CAP_EXCEEDED";

    /// <summary>Companies would exceed the plan's company limit (422).</summary>
    public const string PlanCompanyCapExceeded = "PLAN_COMPANY_CAP_EXCEEDED";

    /// <summary>The access token was issued before a security change (roles, access, password) (401).</summary>
    public const string SessionRevoked = "SESSION_REVOKED";
}
