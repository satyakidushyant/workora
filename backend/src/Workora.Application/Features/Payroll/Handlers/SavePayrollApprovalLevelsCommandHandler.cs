using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handler for <see cref="SavePayrollApprovalLevelsCommand"/>.</summary>
public sealed class SavePayrollApprovalLevelsCommandHandler : IRequestHandler<SavePayrollApprovalLevelsCommand, ApiResponse<PayrollApprovalSetupDto>>
{
    private readonly IPayrollApprovalRepository _approvals;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="SavePayrollApprovalLevelsCommandHandler"/> class.</summary>
    public SavePayrollApprovalLevelsCommandHandler(IPayrollApprovalRepository approvals, ITenantContext tenant, IUnitOfWork unitOfWork)
    {
        _approvals = approvals;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollApprovalSetupDto>> Handle(SavePayrollApprovalLevelsCommand request, CancellationToken cancellationToken)
    {
        if (_tenant.CompanyId is not int companyId) return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.NoCompany);

        var allowed = (await _approvals.RolesWithPermissionAsync(PolicyNames.Payroll.Approve, cancellationToken)).Select(r => r.Id).ToHashSet();
        if (request.Levels.Any(l => !allowed.Contains(l.RoleId)))
        {
            return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.RoleNotApprover,
                new List<FieldError> { new("Levels", PayrollApprovalMessages.RoleNotApprover) });
        }

        await _approvals.ReplaceLevelsAsync(companyId, request.Levels.Select(l => (l.Name.Trim(), l.RoleId)).ToList(), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayrollApprovalSetupDto>.Success(await GetPayrollApprovalLevelsQueryHandler.Setup(_approvals, companyId, cancellationToken),
            request.Levels.Count == 0 ? PayrollApprovalMessages.LevelsCleared : PayrollApprovalMessages.LevelsSaved);
    }
}
