using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.Common;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Handlers;

/// <summary>
/// Handler for <see cref="UpdateMyTenantCommand"/>.
/// </summary>
public class UpdateMyTenantCommandHandler : IRequestHandler<UpdateMyTenantCommand, ApiResponse<TenantProfileDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly ITenantSubscriptionReader _subscriptionReader;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateMyTenantCommandHandler"/> class.
    /// </summary>
    public UpdateMyTenantCommandHandler(
        ITenantContext tenantContext,
        IGenericRepository<Tenant> tenants,
        ITenantSnapshotProvider snapshots,
        ITenantSubscriptionReader subscriptionReader,
        IUnitOfWork unitOfWork)
    {
        _tenantContext = tenantContext;
        _tenants = tenants;
        _snapshots = snapshots;
        _subscriptionReader = subscriptionReader;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(UpdateMyTenantCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, TenancyMessages.NoOrganizationIsSelected);

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
                     ?? throw new NotFoundException(PlatformMessages.OrganizationNotFound);

        tenant.UpdateProfile(request.Name, request.PrimaryEmail, request.Phone, request.LegalName);
        _tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _subscriptionReader, cancellationToken), TenancyMessages.OrganizationUpdated);
    }
}
