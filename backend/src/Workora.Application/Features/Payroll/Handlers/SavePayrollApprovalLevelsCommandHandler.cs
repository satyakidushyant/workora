using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the <see cref="SavePayrollApprovalLevelsCommandHandler"/> class.</summary>
    public SavePayrollApprovalLevelsCommandHandler(IPayrollApprovalRepository approvals, ITenantContext tenant, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _approvals = approvals;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollApprovalSetupDto>> Handle(SavePayrollApprovalLevelsCommand request, CancellationToken cancellationToken)
    {
        if (_tenant.CompanyId is not int companyId) return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.NoCompany);

        var allowed = (await _approvals.RolesWithPermissionAsync(PolicyNames.Payroll.Approve, cancellationToken)).Select(r => r.Id).ToHashSet();
        // A role that is unknown here, or belongs to another organization, resolves to an id no role has.
        var levels = new List<(string Name, int RoleId)>();
        foreach (var level in request.Levels)
        {
            levels.Add((level.Name.Trim(), await _ids.IdOrNoMatchAsync<Role>(level.RoleId, cancellationToken)));
        }

        if (levels.Any(l => !allowed.Contains(l.RoleId)))
        {
            return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.RoleNotApprover,
                new List<FieldError> { new("Levels", PayrollApprovalMessages.RoleNotApprover) });
        }

        await _approvals.ReplaceLevelsAsync(companyId, levels, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayrollApprovalSetupDto>.Success(await GetPayrollApprovalLevelsQueryHandler.Setup(_approvals, _ids, companyId, cancellationToken),
            request.Levels.Count == 0 ? PayrollApprovalMessages.LevelsCleared : PayrollApprovalMessages.LevelsSaved);
    }
}
