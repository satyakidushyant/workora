using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.Common;
using Workora.Application.Features.Users.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="CreateUserCommand"/>.
/// </summary>
public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, ApiResponse<UserDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IMapper _mapper;
    private readonly IUserCompanyAccessRepository _companyAccessRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateUserCommandHandler"/> class.
    /// </summary>
    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IEmployeeRepository employeeRepository,
        ICompanyRepository companyRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IMapper mapper,
        IUserCompanyAccessRepository companyAccessRepository,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _currentUser = currentUser;
        _companyAccessRepository = companyAccessRepository;
        _tenantContext = tenantContext;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _employeeRepository = employeeRepository;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UserDto>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        EmailAddress emailObj;
        try
        {
            emailObj = EmailAddress.Create(request.Email);
        }
        catch (ArgumentException ex)
        {
            return ApiResponse<UserDto>.Fail(ex.Message);
        }

        var isUnique = await _userRepository.IsEmailUniqueAsync(emailObj, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<UserDto>.Fail(UserMessages.EmailAlreadyExists);
        }

        // The chosen role must be one this organization can give, and only the owner can make someone an owner.
        Role? role = null;
        if (request.RoleId.HasValue)
        {
            role = await _roleRepository.GetByUuidAsync(request.RoleId.Value, cancellationToken);
            if (role == null || (_tenantContext.HasTenant && role.IsPlatformRole))
            {
                return ApiResponse<UserDto>.Fail(RoleMessages.NotFound, new List<FieldError> { new("roleId", RoleMessages.NotFound) });
            }

            TenantAdminGuard.EnsureCallerMayChangeOwnerRole(TenantAdminGuard.CallerIsOwner(_currentUser, _tenantContext), false,
                string.Equals(role.Name, RoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));
        }

        var employeeId = await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken);
        if (employeeId.HasValue)
        {
            var (_, linkError) = await EmployeeLoginRules.CheckAsync(_employeeRepository, employeeId.Value, null, cancellationToken);
            if (linkError != null)
            {
                return ApiResponse<UserDto>.Fail(linkError, new List<FieldError> { new("employeeId", linkError) });
            }
        }

        var hashedPassword = _passwordHasher.HashPassword(request.Password);
        var user = User.Create(emailObj, request.FirstName, request.LastName, hashedPassword, employeeId);

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Assign explicit role if requested, otherwise default to Employee role
        if (role != null)
        {
            await _userRepository.AssignUserRolesAsync(user.Id, new[] { role.Id }, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var defaultRole = await _roleRepository.GetByNameAsync(RoleNames.Employee, cancellationToken);
            if (defaultRole != null)
            {
                await _userRepository.AssignUserRolesAsync(user.Id, new[] { defaultRole.Id }, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        // Link Employee back to this User if an Employee was specified
        if (employeeId.HasValue)
        {
            var emp = await _employeeRepository.GetByIdAsync(employeeId.Value, cancellationToken);
            if (emp != null && emp.UserId != user.Id)
            {
                emp.LinkUser(user.Id);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        // A tenant user starts with one company: their employee's company, otherwise the creator's active company,
        // otherwise (support mode without X-Company-Id) the tenant's first company.
        if (user.TenantId is not null)
        {
            int? employeeCompanyId = null;
            if (employeeId.HasValue)
            {
                employeeCompanyId = (await _employeeRepository.GetByIdAsync(employeeId.Value, cancellationToken))?.CompanyId;
            }

            var companyId = employeeCompanyId
                            ?? _tenantContext.CompanyId
                            ?? (_tenantContext.AllowedCompanyIds.Count > 0 ? _tenantContext.AllowedCompanyIds.Min() : null);
            if (companyId is > 0)
            {
                await _companyAccessRepository.ReplaceAsync(user.Id, new[] { companyId.Value }, companyId.Value, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        var freshUser = await _userRepository.GetByIdAsync(user.Id, cancellationToken) ?? user;
        var dto = _mapper.Map<UserDto>(freshUser);

        // Enrich DTO with company metadata
        if (employeeId.HasValue)
        {
            var emp = await _employeeRepository.GetWithFullDetailsAsync(employeeId.Value, cancellationToken);
            if (emp != null)
            {
                dto.EmployeeId = emp.Uuid;
                dto.EmployeeCode = emp.EmployeeCode;
                dto.DepartmentName = emp.Department?.Name;
                var cid = emp.Department?.CompanyId ?? emp.Branch?.CompanyId;
                if (cid.HasValue)
                {
                    var comp = await _companyRepository.GetByIdAsync(cid.Value, cancellationToken);
                    if (comp != null)
                    {
                        dto.CompanyId = comp.Uuid;
                        dto.CompanyName = comp.Name;
                        dto.CompanyCode = comp.Code;
                    }
                }
            }
        }

        return ApiResponse<UserDto>.Success(dto);
    }
}
