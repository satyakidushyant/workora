using Workora.Application.Common.Tenancy;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Roles.DTOs;
namespace Workora.Application.Features.Roles.Commands.SetRolePermissions;

/// <summary>
/// Handler for <see cref="SetRolePermissionsCommand"/>.
/// </summary>
public class SetRolePermissionsCommandHandler : IRequestHandler<SetRolePermissionsCommand, ApiResponse<bool>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetRolePermissionsCommandHandler"/> class.
    /// </summary>
    public SetRolePermissionsCommandHandler(
        IRoleRepository roleRepository, IRoleGuard roleGuard,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SetRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        _roleGuard.EnsureEditable(role);
        await _roleGuard.EnsureAssignableAsync(role.IsPlatformRole, request.PermissionIds, cancellationToken);

        await _roleRepository.SetRolePermissionsAsync(request.RoleId, request.PermissionIds, cancellationToken);

        // Tokens of the role's users carry the old permission list: end them.
        await _userRepository.BumpSecurityVersionForRoleAsync(request.RoleId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.RolePermissionsUpdated.GetDescription());
    }
}
