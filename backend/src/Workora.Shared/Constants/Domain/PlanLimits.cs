namespace Workora.Shared.Constants.Domain;

/// <summary>Limits for subscription plans (FR-01.1). They match the subscription_plans columns.</summary>
public static class PlanLimits
{
    /// <summary>Longest plan name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Longest plan code.</summary>
    public const int CodeMaxLength = 30;

    /// <summary>Longest plan description.</summary>
    public const int DescriptionMaxLength = 500;

    /// <summary>Highest price of a plan for one billing cycle.</summary>
    public const decimal PriceMax = 10_000_000m;

    /// <summary>Most employees (seats) a plan may allow.</summary>
    public const int MaxEmployeesLimit = 1_000_000;

    /// <summary>Most companies a plan may allow.</summary>
    public const int MaxCompaniesLimit = 1_000;

    /// <summary>Longest free trial, in days.</summary>
    public const int TrialDaysMax = 365;

    /// <summary>Letters, digits, underscores and hyphens only.</summary>
    public const string CodePattern = "^[A-Za-z0-9_-]+$";
}
