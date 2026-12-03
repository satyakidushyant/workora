using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a platform subscription plan in the SuperAdmin module.
/// </summary>
public class SubscriptionPlan : AuditableEntity
{
    /// <summary>
    /// Gets the unique plan name.
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Gets the plan description.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the price per employee/user per cycle.
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Gets the maximum allowed active employees under this plan.
    /// </summary>
    public int MaxEmployees { get; private set; }

    /// <summary>
    /// Gets the billing cycle frequency.
    /// </summary>
    public SubscriptionBillingCycle BillingCycle { get; private set; }

    /// <summary>
    /// Gets the unique plan code (e.g. STARTER).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Gets the maximum number of companies (legal entities) a tenant on this plan may own.
    /// </summary>
    public int MaxCompanies { get; private set; } = 1;

    /// <summary>
    /// Gets the trial length in days for new organizations on this plan.
    /// </summary>
    public int TrialDays { get; private set; } = 14;

    /// <summary>
    /// Gets a value indicating whether the plan is offered publicly.
    /// </summary>
    public bool IsPublic { get; private set; } = true;

    private readonly List<PlanModule> _modules = new();

    /// <summary>
    /// Gets the modules included in this plan.
    /// </summary>
    public IReadOnlyCollection<PlanModule> Modules => _modules.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private SubscriptionPlan() { }

    /// <summary>
    /// Factory method to create a new SubscriptionPlan entity.
    /// </summary>
    public static SubscriptionPlan Create(
        string name,
        string description,
        decimal price,
        int maxEmployees,
        SubscriptionBillingCycle billingCycle,
        string? code = null,
        int maxCompanies = 1,
        int trialDays = 14)
    {
        return new SubscriptionPlan
        {
            Code = NormalizeCode(code ?? name),
            MaxCompanies = Math.Max(1, maxCompanies),
            TrialDays = Math.Max(0, trialDays),
            Name = name,
            Description = description,
            Price = price,
            MaxEmployees = maxEmployees,
            BillingCycle = billingCycle,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates subscription plan details.
    /// </summary>
    public void Update(
        string name,
        string description,
        decimal price,
        int maxEmployees,
        SubscriptionBillingCycle billingCycle,
        bool isActive)
    {
        Name = name;
        Description = description;
        Price = price;
        MaxEmployees = maxEmployees;
        BillingCycle = billingCycle;
        IsActive = isActive;
    }

    /// <summary>
    /// Updates the commercial limits of the plan.
    /// </summary>
    public void UpdateLimits(int maxCompanies, int trialDays, bool isPublic)
    {
        MaxCompanies = Math.Max(1, maxCompanies);
        TrialDays = Math.Max(0, trialDays);
        IsPublic = isPublic;
    }

    /// <summary>
    /// Replaces the plan's modules with <paramref name="moduleCodes"/> (duplicates ignored).
    /// </summary>
    public void SetModules(IEnumerable<string> moduleCodes)
    {
        var wanted = moduleCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .ToHashSet();

        _modules.RemoveAll(m => !wanted.Contains(m.ModuleCode));
        foreach (var code in wanted.Where(c => _modules.All(m => m.ModuleCode != c)))
        {
            _modules.Add(PlanModule.Create(code));
        }
    }

    private static string NormalizeCode(string value)
    {
        var chars = value.Trim().ToUpperInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        var code = new string(chars);
        return code.Length > 30 ? code[..30] : code;
    }
}
