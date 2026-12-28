using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>Tells approvers that a payroll run waits for them (FR-28.3); notifications join the caller's save.</summary>
public interface IPayrollApprovalNotices
{
    /// <summary>
    /// A run was just calculated: with approval levels, the holders of the first level's role are told; without, everyone who may
    /// approve payroll in the company. Nothing for a run that is not calculated, has no payslips or has no id yet.
    /// </summary>
    Task RunCalculatedAsync(PayrollRun run, CancellationToken cancellationToken);

    /// <summary>A level signed and <paramref name="next"/> is now waiting: its role's holders are told.</summary>
    Task LevelWaitingAsync(PayrollRun run, PayrollApprovalLevel next, CancellationToken cancellationToken);
}

/// <summary>Default <see cref="IPayrollApprovalNotices"/>.</summary>
public sealed class PayrollApprovalNotices : IPayrollApprovalNotices
{
    private readonly IPayrollApprovalRepository _approvals;
    private readonly INotifier _notifier;

    /// <summary>Initializes a new instance of the <see cref="PayrollApprovalNotices"/> class.</summary>
    public PayrollApprovalNotices(IPayrollApprovalRepository approvals, INotifier notifier)
    {
        _approvals = approvals;
        _notifier = notifier;
    }

    /// <inheritdoc />
    public async Task RunCalculatedAsync(PayrollRun run, CancellationToken cancellationToken)
    {
        if (run.Id <= 0 || run.Status != PayrollStatus.Calculated || run.Payslips.Count == 0) return;

        var first = (await _approvals.LevelsAsync(run.CompanyId, cancellationToken)).OrderBy(l => l.Level).FirstOrDefault();
        if (first != null)
        {
            await LevelWaitingAsync(run, first, cancellationToken);
            return;
        }

        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Payroll.Approve, run.CompanyId),
            new NotificationContent(PayrollApprovalMessages.WaitingTitle,
                string.Format(PayrollApprovalMessages.ReadyFormat, PayrollApprovalView.MonthName(run)),
                NotificationType.Info, RunUrl(run)), cancellationToken);
    }

    /// <inheritdoc />
    public Task LevelWaitingAsync(PayrollRun run, PayrollApprovalLevel next, CancellationToken cancellationToken) =>
        _notifier.NotifyAsync(NotificationRecipients.RoleHolders(next.RoleId, PolicyNames.Payroll.Approve, run.CompanyId),
            new NotificationContent(PayrollApprovalMessages.WaitingTitle,
                string.Format(PayrollApprovalMessages.WaitingFormat, PayrollApprovalView.MonthName(run), next.Name),
                NotificationType.Info, RunUrl(run)), cancellationToken);

    /// <summary>The run's page.</summary>
    public static string RunUrl(PayrollRun run) => $"/app/payroll/runs/{run.Uuid}";
}
