using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Queries;

/// <summary>
/// Gets the current organization's profile, plan, usage and modules (<c>GET /api/v1/tenant</c>).
/// </summary>
public record GetMyTenantQuery : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Handler for <see cref="GetMyTenantQuery"/>.
/// </summary>
public class GetMyTenantQueryHandler : IRequestHandler<GetMyTenantQuery, ApiResponse<TenantProfileDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly ITenantSubscriptionReader _subscriptionReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyTenantQueryHandler"/> class.
    /// </summary>
    public GetMyTenantQueryHandler(ITenantContext tenantContext, IGenericRepository<Tenant> tenants, ITenantSubscriptionReader subscriptionReader)
    {
        _tenantContext = tenantContext;
        _tenants = tenants;
        _subscriptionReader = subscriptionReader;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(GetMyTenantQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, "No organization is selected.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
                     ?? throw new NotFoundException("Organization", tenantId);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _subscriptionReader, cancellationToken));
    }
}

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
        Subscription = await reader.ReadAsync(tenant.Id, cancellationToken)
    };
}
