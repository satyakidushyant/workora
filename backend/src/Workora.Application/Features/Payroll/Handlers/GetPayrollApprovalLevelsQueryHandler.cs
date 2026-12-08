using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handler for <see cref="GetPayrollApprovalLevelsQuery"/>.</summary>
public sealed class GetPayrollApprovalLevelsQueryHandler : IRequestHandler<GetPayrollApprovalLevelsQuery, ApiResponse<PayrollApprovalSetupDto>>
{
    private readonly IPayrollApprovalRepository _approvals;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the <see cref="GetPayrollApprovalLevelsQueryHandler"/> class.</summary>
    public GetPayrollApprovalLevelsQueryHandler(IPayrollApprovalRepository approvals, ITenantContext tenant)
    {
        _approvals = approvals;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollApprovalSetupDto>> Handle(GetPayrollApprovalLevelsQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.CompanyId is not int companyId) return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.NoCompany);
        return ApiResponse<PayrollApprovalSetupDto>.Success(await Setup(_approvals, companyId, cancellationToken));
    }

    /// <summary>The company's chain and the roles a level may use.</summary>
    internal static async Task<PayrollApprovalSetupDto> Setup(IPayrollApprovalRepository approvals, int companyId, CancellationToken cancellationToken)
    {
        var levels = await approvals.LevelsAsync(companyId, cancellationToken);
        var names = await approvals.RoleNamesAsync(levels.Select(l => l.RoleId).Distinct().ToList(), cancellationToken);
        var roles = await approvals.RolesWithPermissionAsync(PolicyNames.Payroll.Approve, cancellationToken);
        return new PayrollApprovalSetupDto(
            levels.Select(l => new PayrollApprovalLevelDto(l.Level, l.Name, l.RoleId, names.GetValueOrDefault(l.RoleId, ""))).ToList(),
            roles.Select(r => new PayrollApproverRoleDto(r.Id, r.Name)).ToList());
    }
}
