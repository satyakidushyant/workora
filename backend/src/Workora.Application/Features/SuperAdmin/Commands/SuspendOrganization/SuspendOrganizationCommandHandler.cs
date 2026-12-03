using FluentValidation;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.SuperAdmin.DTOs;
namespace Workora.Application.Features.SuperAdmin.Commands.SuspendOrganization;

/// <summary>
/// Handler for <see cref="SuspendOrganizationCommand"/>.
/// </summary>
public class SuspendOrganizationCommandHandler : IRequestHandler<SuspendOrganizationCommand, ApiResponse<bool>>
{
    private readonly IGenericRepository<Company> _companyRepository;
    private readonly IGenericRepository<Tenant> _tenantRepository;
    private readonly ITenantSnapshotProvider _tenantSnapshots;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="SuspendOrganizationCommandHandler"/> class.
    /// </summary>
    public SuspendOrganizationCommandHandler(
        IGenericRepository<Company> companyRepository,
        IGenericRepository<Tenant> tenantRepository,
        ITenantSnapshotProvider tenantSnapshots,
        IUnitOfWork unitOfWork)
    {
        _companyRepository = companyRepository;
        _tenantRepository = tenantRepository;
        _tenantSnapshots = tenantSnapshots;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes suspension of an organization.
    /// </summary>
    public async Task<ApiResponse<bool>> Handle(SuspendOrganizationCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(request.Id, cancellationToken);
        if (company == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.OrganizationNotFound.GetDescription());
        }

        company.IsActive = false;
        _companyRepository.Update(company);

        // The organization's tenant status gates sign-in and every API call of its users.
        var tenant = await _tenantRepository.GetByIdAsync(company.TenantId, cancellationToken);
        if (tenant != null)
        {
            tenant.Suspend("Suspended by platform administrator.");
            _tenantRepository.Update(tenant);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (tenant != null)
        {
            await _tenantSnapshots.InvalidateAsync(tenant.Uuid, cancellationToken);
        }

        return ApiResponse<bool>.Success(true, ResponseMessage.OrganizationSuspended.GetDescription());
    }
}
