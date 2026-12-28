using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Application.Features.Authentication.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// Handler for <see cref="GetMyProfileQuery"/>.
/// Retrieves authenticated user profile, active security roles, granular permission catalog, and organizational context.
/// </summary>
public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, ApiResponse<UserProfileDto>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantSnapshotProvider _tenantSnapshots;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyProfileQueryHandler"/> class.
    /// </summary>
    /// <param name="currentUserService">The current user context service.</param>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="employeeRepository">The employee repository.</param>
    /// <param name="permissionRepository">The permission repository.</param>
    /// <param name="tenantContext">The tenant context.</param>
    /// <param name="companyRepository">The company repository.</param>
    public GetMyProfileQueryHandler(
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IEmployeeRepository employeeRepository,
        IPermissionRepository permissionRepository,
        ICompanyRepository companyRepository,
        ITenantContext tenantContext,
        ITenantSnapshotProvider tenantSnapshots,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _tenantContext = tenantContext;
        _tenantSnapshots = tenantSnapshots;
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _permissionRepository = permissionRepository;
        _companyRepository = companyRepository;
    }

    /// <summary>
    /// Handles the query request to retrieve profile details for the currently authenticated user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An API response with the user profile DTO.</returns>
    /// <exception cref="UnauthorizedException">Thrown when user context is null.</exception>
    /// <exception cref="NotFoundException">Thrown when current user does not exist in repository.</exception>
    public async Task<ApiResponse<UserProfileDto>> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var userUuid = _currentUserService.UserId;
        if (userUuid == null)
        {
            throw new UnauthorizedException(AuthMessages.UserIsNotAuthenticated);
        }

        // In support mode the request is inside an organization, whose filter hides the staff account.
        var user = _tenantContext.IsSupportMode
            ? await _userRepository.GetPlatformUserAsync(userUuid.Value, cancellationToken)
            : await _userRepository.GetByUuidAsync(userUuid.Value, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException(nameof(User), userUuid.Value);
        }

        var roles = user.UserRoles
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role.Name)
            .Distinct()
            .ToList();

        if (!roles.Any())
        {
            roles.Add(RoleNames.Employee);
        }

        List<string> permissions;
        if (roles.Contains(RoleNames.SuperAdmin))
        {
            var allPermissions = await _permissionRepository.GetAllAsync(cancellationToken);
            permissions = allPermissions.Select(p => p.Code).Distinct().ToList();
        }
        else
        {
            permissions = user.UserRoles
                .Where(ur => ur.Role != null)
                .SelectMany(ur => ur.Role.RolePermissions)
                .Where(rp => rp.Permission != null)
                .Select(rp => rp.Permission.Code)
                .Distinct()
                .ToList();
        }

        int? companyId = null;
        Guid? companyUuid = null;
        string? companyName = null;
        string? companyCode = null;
        Guid? employeeUuid = null;
        string? employeeCode = null;
        string? departmentName = null;
        string? designationTitle = null;

        if (user.EmployeeId.HasValue)
        {
            var employee = await _employeeRepository.GetWithFullDetailsAsync(user.EmployeeId.Value, cancellationToken);
            if (employee != null)
            {
                employeeUuid = employee.Uuid;
                employeeCode = employee.EmployeeCode;
                departmentName = employee.Department?.Name;
                designationTitle = employee.Designation?.Title;
                if (employee.Branch != null)
                {
                    companyId = employee.Branch.CompanyId;
                    companyName = employee.Branch.Company?.Name;
                    companyCode = employee.Branch.Company?.Code;
                }
            }
        }

        if (!companyId.HasValue)
        {
            var resolvedCompanyId = _tenantContext.ResolveCompanyId(null);
            if (resolvedCompanyId.HasValue && resolvedCompanyId.Value > 0)
            {
                var comp = await _companyRepository.GetByIdAsync(resolvedCompanyId.Value, cancellationToken);
                if (comp != null)
                {
                    companyId = comp.Id;
                    companyUuid = comp.Uuid;
                    companyName = comp.Name;
                    companyCode = comp.Code;
                }
            }
            else
            {
                var defaultComp = await _companyRepository.GetDefaultCompanyAsync(cancellationToken);
                if (defaultComp != null)
                {
                    companyId = defaultComp.Id;
                    companyUuid = defaultComp.Uuid;
                    companyName = defaultComp.Name;
                    companyCode = defaultComp.Code;
                }
            }
        }

        // Session tenancy: the tenant and company come from the request's tenant context (the token), not from guesses.
        TenantSummaryDto? tenantDto = null;
        CompanySummaryDto? activeCompany = null;
        var companyList = new List<CompanySummaryDto>();
        IReadOnlyList<string> modules = Array.Empty<string>();
        SubscriptionSummaryDto? subscription = null;

        if (_tenantContext.TenantUuid is { } tenantUuid)
        {
            var tenant = await _tenantSnapshots.GetByUuidAsync(tenantUuid, cancellationToken);
            if (tenant != null)
            {
                tenantDto = new TenantSummaryDto(tenant.Uuid, tenant.Code, tenant.Name, tenant.Status.ToString());
                modules = tenant.Modules;
                if (tenant.Plan is { } plan)
                {
                    subscription = new SubscriptionSummaryDto(
                        plan.PlanCode,
                        plan.PlanName,
                        plan.Status.ToString(),
                        plan.EndDate,
                        plan.GraceUntil,
                        plan.SeatLimit,
                        plan.CompanyLimit,
                        tenant.IsReadOnly(DateOnly.FromDateTime(DateTime.UtcNow)));
                }

                var access = user.TenantId == tenant.Id ? await _tenantSnapshots.GetUserAccessAsync(user.Uuid, cancellationToken) : null;
                var defaultId = access?.Grants.FirstOrDefault(g => g.IsDefault)?.CompanyId;

                companyList = tenant.Companies
                    .Where(c => c.IsActive && _tenantContext.AllowedCompanyIds.Contains(c.Id))
                    .Select(c => new CompanySummaryDto(c.Uuid, c.Code, c.Name, c.Id == defaultId))
                    .OrderByDescending(c => c.IsDefault)
                    .ThenBy(c => c.Name)
                    .ToList();

                var active = tenant.Companies.FirstOrDefault(c => c.Id == _tenantContext.CompanyId);
                if (active != null)
                {
                    activeCompany = new CompanySummaryDto(active.Uuid, active.Code, active.Name, active.Id == defaultId);
                    companyId = active.Id;
                    companyUuid = active.Uuid;
                    companyName = active.Name;
                    companyCode = active.Code;
                }
            }
        }

        // Only uuids leave the API (FR-AC.17): the employee's company is known by its int key here.
        if (companyUuid == null && companyId is int knownCompanyId)
        {
            companyUuid = (await _ids.FindUuidsAsync<Company>([knownCompanyId], cancellationToken)).TryGetValue(knownCompanyId, out var found) ? found : null;
        }

        var profileDto = new UserProfileDto(
            user.Uuid,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            employeeUuid,
            roles,
            permissions,
            user.Uuid,
            tenantDto?.Uuid,
            companyUuid,
            companyName,
            companyCode,
            employeeCode,
            departmentName,
            designationTitle
        )
        {
            UserType = user.TenantId is null ? "platform" : "tenant",
            Tenant = tenantDto,
            ActiveCompany = activeCompany,
            Companies = companyList,
            SupportMode = _tenantContext.IsSupportMode,
            SupportWriteAllowed = _tenantContext.IsSupportWriteAllowed,
            Modules = modules,
            Subscription = subscription
        };

        return ApiResponse<UserProfileDto>.Success(profileDto);
    }
}
