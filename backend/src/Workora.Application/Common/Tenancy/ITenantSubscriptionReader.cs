using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Builds a <see cref="TenantSubscriptionDto"/>: plan, dates, limits, usage and effective modules.
/// </summary>
public interface ITenantSubscriptionReader
{
    /// <summary>Reads the subscription of tenant <paramref name="tenantId"/>.</summary>
    Task<TenantSubscriptionDto> ReadAsync(int tenantId, CancellationToken cancellationToken);
}
