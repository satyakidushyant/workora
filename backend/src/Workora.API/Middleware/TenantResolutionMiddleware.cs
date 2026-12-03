using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using NLog;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;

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
    private const string PermissionClaim = "permission";
    private static readonly PathString AuthPath = new("/api/v1/auth");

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
        ITenantSnapshotProvider snapshots)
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
            tenantLabel = await ResolvePlatformAsync(context, tenantContext, snapshots);
        }
        else if (userType == TenancyClaims.UserTypeTenant)
        {
            tenantLabel = await ResolveTenantUserAsync(context, tenantContext, snapshots);
        }
        else
        {
            // Token issued before multi-tenancy: it has no tenant, so it must not reach tenant data.
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                "Your session has expired. Please sign in again.");
        }

        using (ScopeContext.PushProperty("TenantId", tenantLabel))
        {
            await _next(context);
        }
    }

    private async Task<string> ResolveTenantUserAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider snapshots)
    {
        if (context.Request.Headers.ContainsKey(TenancyHeaders.TenantId) ||
            context.Request.Headers.ContainsKey(TenancyHeaders.CompanyId))
        {
            _logger.LogWarning("Ignored tenant/company headers sent by a tenant user on {Path}.", context.Request.Path);
        }

        if (!Guid.TryParse(FindClaim(context, TenancyClaims.TenantId), out var tenantUuid))
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                "Your session has expired. Please sign in again.");
        }

        var tenant = await snapshots.GetByUuidAsync(tenantUuid, context.RequestAborted)
                     ?? throw new TenantAccessException(401, TenancyErrorCodes.TenantNotFound, "Your organization was not found.");

        // Auth endpoints (logout, me, change password) stay open so the user can see why access stopped.
        if (!context.Request.Path.StartsWithSegments(AuthPath))
        {
            SessionTenantClaims.EnsureSignInAllowed(tenant);
        }

        if (!Guid.TryParse(FindClaim(context, "sub") ?? FindClaim(context, ClaimTypes.NameIdentifier), out var userUuid))
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                "Your session has expired. Please sign in again.");
        }

        var access = await snapshots.GetUserAccessAsync(userUuid, context.RequestAborted);
        if (access == null || access.TenantId != tenant.Id)
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionUpgradeRequired,
                "Your session has expired. Please sign in again.");
        }

        var isTenantAdmin = context.User.HasClaim(c =>
            (c.Type == ClaimTypes.Role || c.Type == "role") &&
            string.Equals(c.Value, CompanyAccessResolver.TenantAdminRole, StringComparison.OrdinalIgnoreCase));
        var companies = CompanyAccessResolver.Resolve(tenant, access, isTenantAdmin);

        TenantCompanyInfo? company = null;
        if (Guid.TryParse(FindClaim(context, TenancyClaims.CompanyId), out var companyUuid))
        {
            company = companies.Find(companyUuid)
                      ?? throw new TenantAccessException(403, TenancyErrorCodes.CompanyAccessDenied,
                          "You no longer have access to this company. Please sign in again.");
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

    private async Task<string> ResolvePlatformAsync(
        HttpContext context,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider snapshots)
    {
        var tenantHeader = context.Request.Headers[TenancyHeaders.TenantId].ToString();
        if (string.IsNullOrWhiteSpace(tenantHeader))
        {
            tenantContext.SetPlatform();
            return "platform";
        }

        if (!HasPermission(context, TenancyPermissions.Support))
        {
            throw new ForbiddenException("You are not allowed to open an organization in support mode.");
        }

        var reason = context.Request.Headers[TenancyHeaders.SupportReason].ToString();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing,
                $"The {TenancyHeaders.SupportReason} header is required in support mode.");
        }

        if (!Guid.TryParse(tenantHeader, out var tenantUuid))
        {
            throw new TenantAccessException(404, TenancyErrorCodes.TenantNotFound, "Organization not found.");
        }

        var tenant = await snapshots.GetByUuidAsync(tenantUuid, context.RequestAborted)
                     ?? throw new TenantAccessException(404, TenancyErrorCodes.TenantNotFound, "Organization not found.");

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
                throw new TenantAccessException(404, TenancyErrorCodes.CompanyAccessDenied, "Company not found in this organization.");
            }
        }

        var writeAllowed = HasPermission(context, TenancyPermissions.SupportWrite);

        _logger.LogWarning(
            "Support mode: user {UserId} opened tenant {TenantCode} ({Access}) on {Method} {Path}. Reason: {Reason}",
            context.User.FindFirst("sub")?.Value,
            tenant.Code,
            writeAllowed ? "read-write" : "read-only",
            context.Request.Method,
            context.Request.Path,
            reason);

        tenantContext.SetTenant(new TenantContextSnapshot(
            tenant.Id,
            tenant.Uuid,
            tenant.Status,
            company?.Id,
            company?.Uuid,
            companies.Select(c => c.Id).ToArray(),
            IsPlatformUser: true,
            IsSupportMode: true,
            IsSupportWriteAllowed: writeAllowed));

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
        context.User.HasClaim(c => c.Type == PermissionClaim && string.Equals(c.Value, permission, StringComparison.OrdinalIgnoreCase));
}
