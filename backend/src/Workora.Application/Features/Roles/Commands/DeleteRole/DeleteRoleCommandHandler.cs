using Workora.Application.Common.Tenancy;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Roles.DTOs;
namespace Workora.Application.Features.Roles.Commands.DeleteRole;

/// <summary>
/// Handler for <see cref="DeleteRoleCommand"/>.
/// </summary>
public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, ApiResponse<bool>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteRoleCommandHandler"/> class.
    /// </summary>
    public DeleteRoleCommandHandler(IRoleRepository roleRepository, IRoleGuard roleGuard, IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(request.Id, cancellationToken);
        if (role == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        _roleGuard.EnsureEditable(role);

        if (role.IsSystemRole)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.SystemRoleImmutable.GetDescription());
        }

        var inUse = await _roleRepository.IsInUseAsync(request.Id, cancellationToken);
        if (inUse)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.RoleInUseCannotBeDeleted.GetDescription());
        }

        _roleRepository.Remove(role);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.RoleDeleted.GetDescription());
    }
}
