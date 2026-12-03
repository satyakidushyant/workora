using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A per-tenant add-on (<see cref="IsEnabled"/> = true) or removal (false) of one module on top of the plan.
/// </summary>
public class TenantModuleOverride : TenantEntity
{
    /// <summary>Gets the module code.</summary>
    public string ModuleCode { get; private set; } = null!;

    /// <summary>Gets a value indicating whether the module is added (true) or removed (false).</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private TenantModuleOverride() { }

    /// <summary>Creates an override.</summary>
    public static TenantModuleOverride Create(string moduleCode, bool isEnabled) => new()
    {
        ModuleCode = moduleCode.Trim().ToUpperInvariant(),
        IsEnabled = isEnabled
    };

    /// <summary>Changes whether the module is added or removed.</summary>
    public void Set(bool isEnabled) => IsEnabled = isEnabled;
}
