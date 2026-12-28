using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Roles.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Handlers;

/// <summary>
/// Handler for <see cref="SetRolePermissionsCommand"/>.
/// </summary>
public class SetRolePermissionsCommandHandler : IRequestHandler<SetRolePermissionsCommand, ApiResponse<bool>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetRolePermissionsCommandHandler"/> class.
    /// </summary>
    public SetRolePermissionsCommandHandler(
        IRoleRepository roleRepository, IRoleGuard roleGuard,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SetRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByUuidAsync(request.RoleId, cancellationToken);
        if (role == null)
        {
            return ApiResponse<bool>.Fail(RoleMessages.NotFound);
        }

        _roleGuard.EnsureEditable(role);
        var permissionIds = await _ids.RequireIdsAsync<Permission>(request.PermissionIds, cancellationToken);
        await _roleGuard.EnsureAssignableAsync(role.IsPlatformRole, permissionIds, cancellationToken);

        await _roleRepository.SetRolePermissionsAsync(role.Id, permissionIds, cancellationToken);

        // Tokens of the role's users carry the old permission list: end them.
        await _userRepository.BumpSecurityVersionForRoleAsync(role.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, RoleMessages.PermissionsUpdated);
    }
}
