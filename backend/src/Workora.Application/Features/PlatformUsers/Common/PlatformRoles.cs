using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.PlatformUsers.Common;

/// <summary>The roles a Workora staff account can have; each account has exactly one.</summary>
public static class PlatformRoles
{
    /// <summary>SuperAdmin, PlatformSupport and PlatformBilling.</summary>
    public static readonly IReadOnlyList<string> All = new[] { RoleNames.SuperAdmin, RoleNames.PlatformSupport, RoleNames.PlatformBilling };

    /// <summary>True for one of <see cref="All"/>, matched exactly.</summary>
    public static bool IsOne(string? role) => role != null && All.Contains(role);
}
