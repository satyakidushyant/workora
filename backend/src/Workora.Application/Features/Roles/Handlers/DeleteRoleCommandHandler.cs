using MediatR;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Roles.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Handlers;

/// <summary>
/// Handler for <see cref="DeleteRoleCommand"/>.
/// </summary>
public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, ApiResponse<bool>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPayrollApprovalRepository _payrollApprovals;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteRoleCommandHandler"/> class.
    /// </summary>
    public DeleteRoleCommandHandler(IRoleRepository roleRepository, IRoleGuard roleGuard, IUnitOfWork unitOfWork, IPayrollApprovalRepository payrollApprovals)
    {
        _payrollApprovals = payrollApprovals;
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
            return ApiResponse<bool>.Fail(RoleMessages.NotFound);
        }

        _roleGuard.EnsureEditable(role);

        if (role.IsSystemRole)
        {
            return ApiResponse<bool>.Fail(RoleMessages.SystemRoleImmutable);
        }

        var inUse = await _roleRepository.IsInUseAsync(request.Id, cancellationToken);
        if (inUse)
        {
            return ApiResponse<bool>.Fail(RoleMessages.InUseCannotBeDeleted);
        }

        if (await _payrollApprovals.IsRoleUsedAsync(request.Id, cancellationToken))
        {
            return ApiResponse<bool>.Fail(RoleMessages.UsedByPayrollApproval);
        }

        _roleRepository.Remove(role);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, RoleMessages.Deleted);
    }
}
