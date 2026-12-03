namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Error codes returned for tenancy failures. See MultiTenancy_Architecture.md §13.
/// </summary>
public static class TenancyErrorCodes
{
    public const string TenantNotFound = "TENANT_NOT_FOUND";
    public const string TenantSuspended = "TENANT_SUSPENDED";
    public const string TenantCancelled = "TENANT_CANCELLED";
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

/// <summary>
/// Header names used for platform support mode.
/// </summary>
public static class TenancyHeaders
{
    public const string TenantId = "X-Tenant-Id";
    public const string CompanyId = "X-Company-Id";
    public const string SupportReason = "X-Support-Reason";
}

/// <summary>
/// JWT claim names used for tenancy.
/// </summary>
public static class TenancyClaims
{
    public const string TenantId = "tid";
    public const string CompanyId = "cid";
    public const string UserType = "utype";
    public const string UserTypePlatform = "platform";
    public const string UserTypeTenant = "tenant";

    /// <summary>The user's security version when the token was issued.</summary>
    public const string SecurityVersion = "sv";
}

/// <summary>
/// Permission codes that control platform support mode.
/// </summary>
public static class TenancyPermissions
{
    public const string Support = "superadmin.tenant.support";
    public const string SupportWrite = "superadmin.tenant.write";
    public const string SupportSensitive = "superadmin.tenant.sensitive";
}
