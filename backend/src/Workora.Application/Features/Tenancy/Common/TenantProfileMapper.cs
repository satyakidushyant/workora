using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Tenancy.Common;

/// <summary>
/// Maps a tenant to <see cref="TenantProfileDto"/>.
/// </summary>
internal static class TenantProfileMapper
{
    public static async Task<TenantProfileDto> MapAsync(Tenant tenant, ITenantSubscriptionReader reader, CancellationToken cancellationToken) => new()
    {
        Uuid = tenant.Uuid,
        Code = tenant.Code,
        Name = tenant.Name,
        LegalName = tenant.LegalName,
        PrimaryEmail = tenant.PrimaryEmail,
        Phone = tenant.Phone,
        CountryCode = tenant.CountryCode,
        TimeZone = tenant.TimeZone,
        Status = tenant.Status.ToString(),
        SuspendedReason = tenant.SuspendedReason,
        CancelledAt = tenant.CancelledAt,
        PurgeDueAt = tenant.PurgeDueAt,
        DataPurgedAt = tenant.DataPurgedAt,
        Subscription = await reader.ReadAsync(tenant.Id, cancellationToken)
    };
}
