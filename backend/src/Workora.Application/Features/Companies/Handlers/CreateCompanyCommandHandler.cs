using AutoMapper;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Handler for <see cref="CreateCompanyCommand"/>. Every TenantAdmin can use the new company; a creator who is not
/// a TenantAdmin is granted access to it.
/// </summary>
public class CreateCompanyCommandHandler : IRequestHandler<CreateCompanyCommand, ApiResponse<CompanyDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly ITenantContextSetter _tenantContextSetter;
    private readonly ICurrentUserService _currentUser;
    private readonly IGenericRepository<Company> _companies;
    private readonly IGenericRepository<UserCompanyAccess> _access;
    private readonly IUserRepository _users;
    private readonly IPlanLimitService _planLimits;
    private readonly ICompanyProvisioner _provisioner;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateCompanyCommandHandler"/> class.
    /// </summary>
    public CreateCompanyCommandHandler(
        ITenantContext tenantContext,
        ITenantContextSetter tenantContextSetter,
        ICurrentUserService currentUser,
        IGenericRepository<Company> companies,
        IGenericRepository<UserCompanyAccess> access,
        IUserRepository users,
        IPlanLimitService planLimits,
        ICompanyProvisioner provisioner,
        ITenantSnapshotProvider snapshots,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _tenantContext = tenantContext;
        _tenantContextSetter = tenantContextSetter;
        _currentUser = currentUser;
        _companies = companies;
        _access = access;
        _users = users;
        _planLimits = planLimits;
        _provisioner = provisioner;
        _snapshots = snapshots;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyDto>> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, CompanyMessages.SelectOrganizationFirst);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _companies.GetFirstOrDefaultAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken) != null)
        {
            return ApiResponse<CompanyDto>.Fail(string.Format(CompanyMessages.CompanyWithCodeAlreadyExistsInFormat, code));
        }

        // Locks the subscription row: two parallel requests cannot both take the last company slot.
        await _planLimits.EnsureCompanySlotAvailableAsync(tenantId, cancellationToken);

        var company = Company.Create(
            request.Name,
            code,
            request.RegistrationNumber,
            request.TaxId,
            request.Email,
            request.Phone,
            request.Website,
            request.FiscalYearStartMonth,
            request.Currency,
            request.Address);
        company.AssignTenant(tenantId);
        await _companies.AddAsync(company, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The masters below belong to the new company, which was not in this request's allowed list yet.
        _tenantContextSetter.AddAllowedCompany(company.Id);
        await _provisioner.SeedAsync(company, tenantId, DateOnly.FromDateTime(DateTime.UtcNow), tenantIsNew: false, cancellationToken);

        // TenantAdmins see every company; anyone else who may create companies gets access to this one.
        Guid? grantedUserUuid = null;
        if (!_tenantContext.IsSupportMode && _currentUser.UserId is { } userUuid &&
            !_currentUser.IsInRole(RoleNames.TenantAdmin))
        {
            var user = await _users.GetByUuidAsync(userUuid, cancellationToken);
            if (user != null && user.TenantId == tenantId)
            {
                var grant = UserCompanyAccess.Create(user.Id, company.Id, isDefault: false);
                grant.AssignTenant(tenantId);
                await _access.AddAsync(grant, cancellationToken);
                grantedUserUuid = user.Uuid;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_tenantContext.TenantUuid is { } tenantUuid)
        {
            await _snapshots.InvalidateAsync(tenantUuid, cancellationToken);
        }

        if (grantedUserUuid is { } granted)
        {
            await _snapshots.InvalidateUserAccessAsync(granted, cancellationToken);
        }

        return ApiResponse<CompanyDto>.Success(_mapper.Map<CompanyDto>(company), CompanyMessages.CompanyCreated);
    }
}
