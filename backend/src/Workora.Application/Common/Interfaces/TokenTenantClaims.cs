namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Tenant claims written into an access token (only public uuids, never internal ids).
/// </summary>
/// <param name="TenantUuid">The tenant (organization) uuid — claim <c>tid</c>.</param>
/// <param name="CompanyUuid">The active company uuid — claim <c>cid</c>.</param>
public sealed record TokenTenantClaims(Guid TenantUuid, Guid? CompanyUuid);
