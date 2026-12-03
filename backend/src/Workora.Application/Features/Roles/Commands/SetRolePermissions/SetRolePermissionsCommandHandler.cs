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
    private readonly RoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetRolePermissionsCommandHandler"/> class.
    /// </summary>
    public SetRolePermissionsCommandHandler(
        IRoleRepository roleRepository, RoleGuard roleGuard,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SetRolePermissionsCommand request, CancellationToken ct)
    {
        var role = await _roleRepository.GetByIdAsync(request.RoleId, ct);
        if (role == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        _roleGuard.EnsureEditable(role);
        await _roleGuard.EnsureAssignableAsync(role.IsPlatformRole, request.PermissionIds, ct);

        await _roleRepository.SetRolePermissionsAsync(request.RoleId, request.PermissionIds, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ApiResponse<bool>.Success(true, ResponseMessage.RolePermissionsUpdated.GetDescription());
    }
}
