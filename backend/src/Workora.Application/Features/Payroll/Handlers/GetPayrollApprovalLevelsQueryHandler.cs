using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the <see cref="GetPayrollApprovalLevelsQueryHandler"/> class.</summary>
    public GetPayrollApprovalLevelsQueryHandler(IPayrollApprovalRepository approvals, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _approvals = approvals;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollApprovalSetupDto>> Handle(GetPayrollApprovalLevelsQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.CompanyId is not int companyId) return ApiResponse<PayrollApprovalSetupDto>.Fail(PayrollApprovalMessages.NoCompany);
        return ApiResponse<PayrollApprovalSetupDto>.Success(await Setup(_approvals, _ids, companyId, cancellationToken));
    }

    /// <summary>The company's chain and the roles a level may use.</summary>
    internal static async Task<PayrollApprovalSetupDto> Setup(IPayrollApprovalRepository approvals, IEntityIdResolver ids, int companyId, CancellationToken cancellationToken)
    {
        var levels = await approvals.LevelsAsync(companyId, cancellationToken);
        var names = await approvals.RoleNamesAsync(levels.Select(l => l.RoleId).Distinct().ToList(), cancellationToken);
        var roles = await approvals.RolesWithPermissionAsync(PolicyNames.Payroll.Approve, cancellationToken);
        var uuids = await ids.FindUuidsAsync<Role>(levels.Select(l => l.RoleId).Concat(roles.Select(r => r.Id)).Distinct().ToList(), cancellationToken);
        return new PayrollApprovalSetupDto(
            levels.Select(l => new PayrollApprovalLevelDto(l.Level, l.Name, uuids.GetValueOrDefault(l.RoleId), names.GetValueOrDefault(l.RoleId, ""))).ToList(),
            roles.Select(r => new PayrollApproverRoleDto(uuids.GetValueOrDefault(r.Id), r.Name)).ToList());
    }
}
