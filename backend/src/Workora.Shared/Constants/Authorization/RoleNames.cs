namespace Workora.Shared.Constants.Authorization;

/// <summary>Names of the system roles created by the database seeder.</summary>
public static class RoleNames
{
    /// <summary>Platform owner with access to every organization.</summary>
    public const string SuperAdmin = "SuperAdmin";

    /// <summary>Platform support staff (read-only support mode).</summary>
    public const string PlatformSupport = "PlatformSupport";

    /// <summary>Platform billing staff.</summary>
    public const string PlatformBilling = "PlatformBilling";

    /// <summary>Organization owner; implicitly has every company of the organization.</summary>
    public const string TenantAdmin = "TenantAdmin";

    /// <summary>Human resources administrator.</summary>
    public const string HRAdmin = "HRAdmin";

    /// <summary>Company administrator.</summary>
    public const string CompanyAdmin = "CompanyAdmin";

    /// <summary>Finance and payroll administrator.</summary>
    public const string FinanceManager = "FinanceManager";

    /// <summary>People manager.</summary>
    public const string Manager = "Manager";

    /// <summary>Default self-service role.</summary>
    public const string Employee = "Employee";
}
