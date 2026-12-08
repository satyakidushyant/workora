using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>The signed-in user as the approval chain sees them.</summary>
/// <param name="Id">The user's id (0 when not found).</param>
/// <param name="Name">The user's name.</param>
/// <param name="RoleIds">The user's roles.</param>
public sealed record PayrollApprover(int Id, string Name, IReadOnlyCollection<int> RoleIds);

/// <summary>Loads what the approval chain needs: the signed-in user and a run's approval view.</summary>
public interface IPayrollApprovalLoader
{
    /// <summary>The signed-in user with their roles.</summary>
    Task<PayrollApprover> CurrentUserAsync(CancellationToken cancellationToken);

    /// <summary>The run's approval as the signed-in user sees it.</summary>
    Task<PayrollRunApprovalsDto> ViewAsync(PayrollRun run, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class PayrollApprovalLoader : IPayrollApprovalLoader
{
    private readonly IPayrollApprovalRepository _approvals;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="PayrollApprovalLoader"/> class.</summary>
    public PayrollApprovalLoader(IPayrollApprovalRepository approvals, IUserRepository users, ICurrentUserService currentUser)
    {
        _approvals = approvals;
        _users = users;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<PayrollApprover> CurrentUserAsync(CancellationToken cancellationToken)
    {
        var user = _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        if (user == null) return new PayrollApprover(0, "", Array.Empty<int>());
        return new PayrollApprover(user.Id, $"{user.FirstName} {user.LastName}".Trim(), await _approvals.RoleIdsOfUserAsync(user.Id, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<PayrollRunApprovalsDto> ViewAsync(PayrollRun run, CancellationToken cancellationToken)
    {
        var levels = await _approvals.LevelsAsync(run.CompanyId, cancellationToken);
        var history = await _approvals.HistoryAsync(run.Id, cancellationToken);
        var roleIds = levels.Select(l => l.RoleId).Concat(history.Select(h => h.RoleId)).Distinct().ToList();
        var roleNames = await _approvals.RoleNamesAsync(roleIds, cancellationToken);
        var me = await CurrentUserAsync(cancellationToken);
        return PayrollApprovalView.Build(run, levels, history, roleNames, me.Id, me.RoleIds, _currentUser.HasPermission(PolicyNames.Payroll.Approve));
    }
}
