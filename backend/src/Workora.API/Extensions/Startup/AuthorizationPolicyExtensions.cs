using Microsoft.AspNetCore.Authorization;
using Workora.API.Policies;
using Workora.Shared.Constants.Authorization;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Extension methods for configuring application authorization policies and providers.
/// </summary>
public static class AuthorizationPolicyExtensions
{
    /// <summary>
    /// Registers authorization policies, permission handlers, and dynamic policy providers.
    /// </summary>
    /// <param name="services">The service collection instance.</param>
    /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddWorkoraAuthorization(this IServiceCollection services)
    {
        // Register dynamic permission policy provider and handler
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddAuthorization(options =>
        {
            // Module 1: Authentication Policies
            options.AddPolicy(PolicyNames.Auth.Logout, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Auth.ChangePassword, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Auth.Me, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Auth.Sessions, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Auth.LogoutAll, policy => policy.RequireAuthenticatedUser());

            // Module 2: Users Module Policies
            options.AddPolicy(PolicyNames.Users.View, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.Update, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.Deactivate, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.Activate, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.AssignRoles, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.Delete, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Users.ResetPassword, policy => policy.RequireAuthenticatedUser());

            // Module 3: Roles Module Policies
            options.AddPolicy(PolicyNames.Roles.View, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Roles.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Roles.Update, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Roles.Delete, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Roles.ManagePermissions, policy => policy.RequireAuthenticatedUser());

            // Module 4: Permissions Module Policies
            options.AddPolicy(PolicyNames.Permissions.View, policy => policy.RequireAuthenticatedUser());
        });


        return services;
    }
}
