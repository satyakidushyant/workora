using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.SuperAdmin.DTOs;

/// <summary>
/// A subscription plan.
/// </summary>
public class SubscriptionPlanDto
{
    /// <summary>Gets or sets the uuid, the plan's only identifier outside the API (FR-02.12).</summary>
    public Guid Uuid { get; set; }

    /// <summary>Gets or sets the unique code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Gets or sets the price per cycle.</summary>
    public decimal Price { get; set; }

    /// <summary>Gets or sets the seat limit (active employees).</summary>
    public int MaxEmployees { get; set; }

    /// <summary>Gets or sets the company limit.</summary>
    public int MaxCompanies { get; set; }

    /// <summary>Gets or sets the trial length in days.</summary>
    public int TrialDays { get; set; }

    /// <summary>Gets or sets a value indicating whether the plan is offered publicly.</summary>
    public bool IsPublic { get; set; }

    /// <summary>Gets or sets the billing cycle.</summary>
    public SubscriptionBillingCycle BillingCycle { get; set; }

    /// <summary>Gets or sets a value indicating whether the plan is active.</summary>
    public bool IsActive { get; set; }

    /// <summary>Gets or sets the included module codes.</summary>
    public List<string> Modules { get; set; } = new();

    /// <summary>Maps a plan (with its modules loaded).</summary>
    public static SubscriptionPlanDto From(SubscriptionPlan plan) => new()
    {
        Uuid = plan.Uuid,
        Code = plan.Code,
        Name = plan.Name,
        Description = plan.Description ?? string.Empty,
        Price = plan.Price,
        MaxEmployees = plan.MaxEmployees,
        MaxCompanies = plan.MaxCompanies,
        TrialDays = plan.TrialDays,
        IsPublic = plan.IsPublic,
        BillingCycle = plan.BillingCycle,
        IsActive = plan.IsActive,
        Modules = plan.Modules.Select(m => m.ModuleCode).OrderBy(m => m, StringComparer.Ordinal).ToList()
    };
}
