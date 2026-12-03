using Microsoft.AspNetCore.Mvc.Filters;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Shared.Constants;

namespace Workora.API.Filters;

/// <summary>
/// Requires the request's tenant to be licensed for at least one of the given modules
/// (MultiTenancy_Architecture.md §8.2). Otherwise the request fails with <c>403 MODULE_NOT_LICENSED</c>.
/// Requests without a tenant (anonymous, platform scope) are not checked here; permissions still apply.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class RequiresModuleAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RequiresModuleAttribute"/> class.
    /// </summary>
    /// <param name="moduleCodes">Module codes; any one of them is enough.</param>
    public RequiresModuleAttribute(params string[] moduleCodes)
    {
        ModuleCodes = moduleCodes;
    }

    /// <summary>Gets the module codes.</summary>
    public IReadOnlyList<string> ModuleCodes { get; }

    /// <summary>Runs before the permission policies.</summary>
    public int Order => -1000;

    /// <inheritdoc />
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // A method-level attribute replaces the controller-level one.
        var nearest = context.ActionDescriptor.FilterDescriptors
            .Where(f => f.Filter is RequiresModuleAttribute)
            .OrderByDescending(f => f.Scope)
            .Select(f => f.Filter)
            .FirstOrDefault();
        if (!ReferenceEquals(nearest, this))
        {
            return;
        }

        var services = context.HttpContext.RequestServices;
        var tenantContext = services.GetRequiredService<ITenantContext>();
        if (!tenantContext.HasTenant || tenantContext.TenantUuid is not { } tenantUuid)
        {
            return;
        }

        var snapshots = services.GetRequiredService<ITenantSnapshotProvider>();
        var tenant = await snapshots.GetByUuidAsync(tenantUuid, context.HttpContext.RequestAborted);
        if (tenant != null && ModuleCodes.Any(tenant.HasModule))
        {
            return;
        }

        throw new TenantAccessException(403, TenancyErrorCodes.ModuleNotLicensed,
            "This feature is not included in your organization's plan.",
            new { modules = ModuleCodes });
    }
}
