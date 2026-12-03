using FluentValidation;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="SetUserCompanyAccessCommand"/>.
/// </summary>
public class SetUserCompanyAccessCommandHandler
    : IRequestHandler<SetUserCompanyAccessCommand, ApiResponse<List<UserCompanyAccessDto>>>
{
    private readonly IUserRepository _userRepository;
    private readonly IGenericRepository<Company> _companyRepository;
    private readonly IUserCompanyAccessRepository _accessRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantSnapshotProvider _tenantSnapshots;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetUserCompanyAccessCommandHandler"/> class.
    /// </summary>
    public SetUserCompanyAccessCommandHandler(
        IUserRepository userRepository,
        IGenericRepository<Company> companyRepository,
        IUserCompanyAccessRepository accessRepository,
        ITenantContext tenantContext,
        ITenantSnapshotProvider tenantSnapshots,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _companyRepository = companyRepository;
        _accessRepository = accessRepository;
        _tenantContext = tenantContext;
        _tenantSnapshots = tenantSnapshots;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<List<UserCompanyAccessDto>>> Handle(SetUserCompanyAccessCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            return ApiResponse<List<UserCompanyAccessDto>>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        if (user.TenantId is not { } tenantId)
        {
            return ApiResponse<List<UserCompanyAccessDto>>.Fail("Platform users do not have company access.");
        }

        var uuids = request.CompanyUuids.Distinct().ToList();
        var companies = _companyRepository.GetQueryable()
            .Where(c => uuids.Contains(c.Uuid) && c.TenantId == tenantId)
            .ToList();

        if (companies.Count != uuids.Count)
        {
            return ApiResponse<List<UserCompanyAccessDto>>.Fail(ResponseMessage.CompanyNotFound.GetDescription());
        }

        // A tenant user can only hand out companies they can use themselves.
        if (_tenantContext.HasTenant && !_tenantContext.BypassTenantFilter &&
            companies.Any(c => !_tenantContext.AllowedCompanyIds.Contains(c.Id)))
        {
            throw new TenantAccessException(403, TenancyErrorCodes.CompanyAccessDenied, "You do not have access to one of these companies.");
        }

        var defaultCompany = companies.Single(c => c.Uuid == request.DefaultCompanyUuid);
        await _accessRepository.ReplaceAsync(user.Id, companies.Select(c => c.Id).ToList(), defaultCompany.Id, cancellationToken);

        // An old token may name a company the user no longer has: end it.
        user.BumpSecurityVersion();
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _tenantSnapshots.InvalidateUserAccessAsync(user.Uuid, cancellationToken);

        var result = companies
            .OrderByDescending(c => c.Id == defaultCompany.Id)
            .ThenBy(c => c.Name)
            .Select(c => new UserCompanyAccessDto(c.Uuid, c.Code, c.Name, c.Id == defaultCompany.Id))
            .ToList();

        return ApiResponse<List<UserCompanyAccessDto>>.Success(result);
    }
}
