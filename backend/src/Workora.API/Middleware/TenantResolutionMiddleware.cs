using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using NLog;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;

namespace Workora.API.Middleware;

/// <summary>
/// Sets the request's tenant scope from the access token (MultiTenancy_Architecture.md §4).
/// Runs after authentication. The tenant always comes from the signed token, never from the request body or URL.
/// <list type="bullet">
/// <item>Anonymous requests keep the empty scope, which matches no tenant rows (fail closed).</item>
/// <item>Tenant users get their tenant and active company from the <c>tid</c>/<c>cid</c> claims.</item>
/// <item>Platform users get the platform scope, or support mode for one tenant via <c>X-Tenant-Id</c>.</item>
/// </list>
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private static readonly PathString AuthPath = new("/api/v1/auth");
    private static readonly PathString TenantPath = new("/api/v1/tenant");

    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantResolutionMiddleware"/> class.
    /// </summary>
    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Resolves the tenant scope and calls the next middleware.
    /// </summary>
    public async Task InvokeAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantContext currentTenant,
        ITenantSnapshotProvider snapshots,
        ISupportAccessAuditor supportAuditor,
        ISessionStateProvider sessions,
        IClientInfo client)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var userType = FindClaim(context, TenancyClaims.UserType);
        string tenantLabel;

        if (userType == TenancyClaims.UserTypePlatform)
        {
            await EnsureSessionCurrentAsync(context, snapshots, sessions);
            tenantLabel = await ResolvePlatformAsync(context, tenantContext, snapshots, supportAuditor, client);
        }
        else if (userType == TenancyClaims.UserTypeTenant)
        {
            tenantLabel = await ResolveTenantUserAsync(context, tenantContext, snapshots, sessions);
        }
        else
        {
            // Token issued before multi-tenancy: it has no tenant, so it must not reach tenant data.
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                TenancyMessages.YourSessionHasExpiredPleaseSign);
        }

        // Every log line of the request carries the tenant, company and support flag (§10).
        using (ScopeContext.PushProperty("TenantId", tenantLabel))
        using (ScopeContext.PushProperty("CompanyId", currentTenant.CompanyId?.ToString() ?? "-"))
        using (ScopeContext.PushProperty("SupportMode", currentTenant.IsSupportMode))
        {
            await _next(context);
        }
    }

    private async Task<string> ResolveTenantUserAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider snapshots,
        ISessionStateProvider sessions)
    {
        if (context.Request.Headers.ContainsKey(TenancyHeaders.TenantId) ||
            context.Request.Headers.ContainsKey(TenancyHeaders.CompanyId))
        {
            _logger.LogWarning(TenancyLogMessages.IgnoredTenantCompanyHeadersSentBy, context.Request.Path);
        }

        if (!Guid.TryParse(FindClaim(context, TenancyClaims.TenantId), out var tenantUuid))
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                TenancyMessages.YourSessionHasExpiredPleaseSign);
        }

        var tenant = await snapshots.GetByUuidAsync(tenantUuid, context.RequestAborted)
                     ?? throw new TenantAccessException(401, TenancyErrorCodes.TenantNotFound, TenancyMessages.YourOrganizationWasNotFound);

        var access = await EnsureSessionCurrentAsync(context, snapshots, sessions);
        if (access.TenantId != tenant.Id)
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                TenancyMessages.YourSessionHasExpiredPleaseSign);
        }

        var isTenantAdmin = context.User.HasClaim(c =>
            (c.Type == ClaimTypes.Role || c.Type == ClaimNames.Role) &&
            string.Equals(c.Value, RoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));

        EnsureTenantStatusAllows(context, tenant, isTenantAdmin);

        var companies = CompanyAccessResolver.Resolve(tenant, access, isTenantAdmin);

        TenantCompanyInfo? company = null;
        if (Guid.TryParse(FindClaim(context, TenancyClaims.CompanyId), out var companyUuid))
        {
            company = companies.Find(companyUuid)
                      ?? throw new TenantAccessException(403, TenancyErrorCodes.CompanyAccessDenied,
                          TenancyMessages.YouNoLongerHaveAccessTo);
        }

        tenantContext.SetTenant(new TenantContextSnapshot(
            tenant.Id,
            tenant.Uuid,
            tenant.Status,
            company?.Id,
            company?.Uuid,
            companies.Allowed.Select(c => c.Id).ToArray()));

        return tenant.Code;
    }

    /// <summary>
    /// Blocks requests the tenant's lifecycle status does not allow (MultiTenancy_Architecture.md §9.1).
    /// Auth endpoints (logout, me, change password) stay open so the user can see why access stopped.
    /// </summary>
    private static void EnsureTenantStatusAllows(HttpContext context, TenantInfo tenant, bool isTenantAdmin)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments(AuthPath))
        {
            return;
        }

        if (tenant.Status == Domain.Enums.TenantStatus.Suspended && isTenantAdmin)
        {
            // A TenantAdmin of a suspended tenant may only read the organization (plan and billing) page.
            if (path.StartsWithSegments(TenantPath) && HttpMethods.IsGet(context.Request.Method))
            {
                return;
            }

            throw new TenantAccessException(403, TenancyErrorCodes.TenantSuspended,
                TenancyMessages.YourOrganizationsAccountIsSuspendedPlease);
        }

        SessionTenantClaims.EnsureSignInAllowed(tenant);

        if (IsWrite(context.Request.Method) && tenant.IsReadOnly(DateOnly.FromDateTime(DateTime.UtcNow)))
        {
            throw new TenantAccessException(402, TenancyErrorCodes.SubscriptionExpired,
                TenancyMessages.YourOrganizationsSubscriptionHasExpiredData);
        }
    }

    /// <summary>
    /// Checks that the user still exists, is active and that the token's security version (claim <c>sv</c>)
    /// is the current one. Role, company access and password changes raise the version. Then checks that the token's
    /// sign-in session (claim <c>sid</c>) was not signed out (FR-03.6); tokens without one pass until they expire.
    /// </summary>
    private static async Task<UserAccessInfo> EnsureSessionCurrentAsync(HttpContext context, ITenantSnapshotProvider snapshots, ISessionStateProvider sessions)
    {
        if (!Guid.TryParse(FindClaim(context, ClaimNames.Subject) ?? FindClaim(context, ClaimTypes.NameIdentifier), out var userUuid))
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                TenancyMessages.YourSessionHasExpiredPleaseSign);
        }

        var access = await snapshots.GetUserAccessAsync(userUuid, context.RequestAborted);
        if (access == null || !access.IsActive)
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionRevoked,
                TenancyMessages.YourSessionHasEndedPleaseSign);
        }

        if (!int.TryParse(FindClaim(context, TenancyClaims.SecurityVersion), out var tokenVersion) ||
            tokenVersion != access.SecurityVersion)
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionRevoked,
                TenancyMessages.YourAccessHasChangedPleaseRefresh);
        }

        await SessionRevocationCheck.EnsureActiveAsync(FindClaim(context, TenancyClaims.SessionId), sessions, context.RequestAborted);
        return access;
    }

    private static bool IsWrite(string method) =>
        !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));

    private async Task<string> ResolvePlatformAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider snapshots,
        ISupportAccessAuditor supportAuditor,
        IClientInfo client)
    {
        var tenantHeader = context.Request.Headers[TenancyHeaders.TenantId].ToString();
        if (string.IsNullOrWhiteSpace(tenantHeader))
        {
            tenantContext.SetPlatform();
            return "platform";
        }

        if (!HasPermission(context, TenancyPermissions.Support))
        {
            throw new ForbiddenException(TenancyMessages.YouAreNotAllowedToOpen);
        }

        var reason = context.Request.Headers[TenancyHeaders.SupportReason].ToString();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing,
                string.Format(TenancyMessages.HeaderIsRequiredInSupportModeFormat, TenancyHeaders.SupportReason));
        }

        if (!Guid.TryParse(tenantHeader, out var tenantUuid))
        {
            throw new TenantAccessException(404, TenancyErrorCodes.TenantNotFound, PlatformMessages.OrganizationNotFound);
        }

        var tenant = await snapshots.GetByUuidAsync(tenantUuid, context.RequestAborted)
                     ?? throw new TenantAccessException(404, TenancyErrorCodes.TenantNotFound, PlatformMessages.OrganizationNotFound);

        var companies = tenant.Companies.ToList();
        TenantCompanyInfo? company = null;
        var companyHeader = context.Request.Headers[TenancyHeaders.CompanyId].ToString();
        if (!string.IsNullOrWhiteSpace(companyHeader))
        {
            company = Guid.TryParse(companyHeader, out var companyUuid)
                ? companies.FirstOrDefault(c => c.Uuid == companyUuid)
                : null;

            if (company == null)
            {
                throw new TenantAccessException(404, TenancyErrorCodes.CompanyAccessDenied, TenancyMessages.CompanyNotFoundInThisOrganization);
            }
        }

        // Read-only unless the staff member may write and this session chose to allow changes (FR-AC.5a).
        var writeAllowed = HasPermission(context, TenancyPermissions.SupportWrite) &&
                           string.Equals(context.Request.Headers[TenancyHeaders.SupportWrite].ToString(), "true", StringComparison.OrdinalIgnoreCase);

        _logger.LogWarning(
            TenancyLogMessages.SupportModeUserOpenedTenantOn,
            context.User.FindFirst(ClaimNames.Subject)?.Value,
            tenant.Code,
            writeAllowed ? "read-write" : "read-only",
            context.Request.Method,
            context.Request.Path,
            reason);

        await supportAuditor.RecordAsync(new SupportAccessEntry(
            tenant.Id,
            FindClaim(context, ClaimNames.Subject) ?? FindClaim(context, ClaimTypes.NameIdentifier),
            context.User.FindFirst("email")?.Value ?? context.User.FindFirst(ClaimTypes.Email)?.Value,
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            reason,
            writeAllowed,
            client.IpAddress,
            client.UserAgent), context.RequestAborted);

        tenantContext.SetTenant(new TenantContextSnapshot(
            tenant.Id,
            tenant.Uuid,
            tenant.Status,
            company?.Id,
            company?.Uuid,
            companies.Select(c => c.Id).ToArray(),
            IsPlatformUser: true,
            IsSupportMode: true,
            IsSupportWriteAllowed: writeAllowed,
            IsSupportSensitiveAllowed: HasPermission(context, TenancyPermissions.SupportSensitive)));

        return tenant.Code;
    }

    /// <summary>
    /// Reads a tenancy claim. The JWT handler maps some short claim names on the way in
    /// (for example <c>tid</c> becomes the Microsoft "tenantid" claim type), so both forms are checked.
    /// </summary>
    private static string? FindClaim(HttpContext context, string shortName)
    {
        var value = context.User.FindFirst(shortName)?.Value;
        if (value != null)
        {
            return value;
        }

        return JsonWebTokenHandler.DefaultInboundClaimTypeMap.TryGetValue(shortName, out var mappedType)
            ? context.User.FindFirst(mappedType)?.Value
            : null;
    }

    private static bool HasPermission(HttpContext context, string permission) =>
        context.User.HasClaim(c => c.Type == ClaimNames.Permission && string.Equals(c.Value, permission, StringComparison.OrdinalIgnoreCase));
}
