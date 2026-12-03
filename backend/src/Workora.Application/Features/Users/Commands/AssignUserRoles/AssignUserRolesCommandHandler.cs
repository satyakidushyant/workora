using Workora.Domain.Entities;
using Workora.Application.Common.Tenancy;
using Workora.Application.Common.Interfaces;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Users.DTOs;
namespace Workora.Application.Features.Users.Commands.AssignUserRoles;

/// <summary>
/// Handler for <see cref="AssignUserRolesCommand"/>.
/// </summary>
public class AssignUserRolesCommandHandler : IRequestHandler<AssignUserRolesCommand, ApiResponse<bool>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGenericRepository<Role> _roleRepository;
    private readonly ITenantSnapshotProvider _tenantSnapshots;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignUserRolesCommandHandler"/> class.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="unitOfWork">The unit of work.</param>
    public AssignUserRolesCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IGenericRepository<Role> roleRepository,
        ITenantSnapshotProvider tenantSnapshots)
    {
        _roleRepository = roleRepository;
        _tenantSnapshots = tenantSnapshots;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(AssignUserRolesCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var roleIds = request.RoleIds ?? new List<int>();

        // Only roles visible in this scope exist for the caller (own custom roles and shared system roles).
        var roles = _roleRepository.GetQueryable().Where(r => roleIds.Contains(r.Id)).ToList();
        if (roles.Count != roleIds.Distinct().Count())
        {
            return ApiResponse<bool>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        RoleGuard.EnsureAssignableTo(user, roles);

        var keepsTenantAdmin = roles.Any(r => string.Equals(r.Name, CompanyAccessResolver.TenantAdminRole, StringComparison.OrdinalIgnoreCase));
        if (!keepsTenantAdmin)
        {
            await TenantAdminGuard.EnsureNotLastAdminAsync(user, _userRepository, cancellationToken);
        }

        await _userRepository.AssignUserRolesAsync(request.UserId, roles.Select(r => r.Id).ToList(), cancellationToken);

        // Old access tokens carry the old roles and permissions: end them.
        user.BumpSecurityVersion();
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Roles decide company access (TenantAdmin has every company).
        await _tenantSnapshots.InvalidateUserAccessAsync(user.Uuid, cancellationToken);

        return ApiResponse<bool>.Success(true);
    }
}
