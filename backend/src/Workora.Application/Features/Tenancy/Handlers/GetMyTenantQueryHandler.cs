using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.Common;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Handlers;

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
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, TenancyMessages.NoOrganizationIsSelected);

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
                     ?? throw new NotFoundException(PlatformMessages.OrganizationNotFound);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _subscriptionReader, cancellationToken));
    }
}
