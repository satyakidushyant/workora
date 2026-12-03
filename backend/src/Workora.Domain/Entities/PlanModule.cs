using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A module included in a subscription plan (platform scope, no tenant).
/// </summary>
public class PlanModule : BaseEntity
{
    /// <summary>Gets the plan id.</summary>
    public int PlanId { get; private set; }

    /// <summary>Gets the module code (see <c>ModuleCodes</c>).</summary>
    public string ModuleCode { get; private set; } = null!;

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private PlanModule() { }

    /// <summary>Creates a plan module row.</summary>
    public static PlanModule Create(string moduleCode) => new() { ModuleCode = moduleCode.Trim().ToUpperInvariant() };
}
