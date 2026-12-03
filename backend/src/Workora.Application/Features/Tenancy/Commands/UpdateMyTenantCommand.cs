using FluentValidation;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Commands;

/// <summary>
/// Updates the current organization's profile (<c>PUT /api/v1/tenant</c>, permission <c>tenant.manage</c>).
/// </summary>
/// <param name="Name">Display name.</param>
/// <param name="PrimaryEmail">Contact email.</param>
/// <param name="Phone">Phone.</param>
/// <param name="LegalName">Legal name of the group.</param>
public record UpdateMyTenantCommand(string Name, string PrimaryEmail, string? Phone, string? LegalName) : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Validator for <see cref="UpdateMyTenantCommand"/>.
/// </summary>
public class UpdateMyTenantCommandValidator : AbstractValidator<UpdateMyTenantCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateMyTenantCommandValidator"/> class.
    /// </summary>
    public UpdateMyTenantCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.LegalName).MaximumLength(200);
    }
}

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
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, "No organization is selected.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
                     ?? throw new NotFoundException("Organization", tenantId);

        tenant.UpdateProfile(request.Name, request.PrimaryEmail, request.Phone, request.LegalName);
        _tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _subscriptionReader, cancellationToken), "Organization updated.");
    }
}
