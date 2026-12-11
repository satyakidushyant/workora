using System.Globalization;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>Builds what a run's approval looks like to one user (FR-28.3).</summary>
public static class PayrollApprovalView
{
    /// <summary>The step a level is at.</summary>
    public static class StepStatus
    {
        public const string Signed = "Signed";
        public const string Waiting = "Waiting";
        public const string Later = "Later";
    }

    /// <summary>"November 2026", or "November 2026 (Pune)" for a branch run (FR-28.1) whose branch is loaded.</summary>
    public static string MonthName(PayrollRun run)
    {
        var month = new DateTime(run.PeriodYear, run.PeriodMonth, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        return run.Branch == null ? month : string.Format(PayrollMessages.RunOfBranchFormat, month, run.Branch.Name);
    }

    /// <summary>The run's approval as this user sees it.</summary>
    /// <param name="run">The run.</param>
    /// <param name="levels">Its company's chain.</param>
    /// <param name="history">Everything done on the run, oldest first.</param>
    /// <param name="roleNames">Names of the roles of the levels and of the history.</param>
    /// <param name="userId">The user.</param>
    /// <param name="userRoleIds">The user's roles.</param>
    /// <param name="mayApprove">Whether the user holds <c>payroll.approve</c>.</param>
    public static PayrollRunApprovalsDto Build(PayrollRun run, IReadOnlyList<PayrollApprovalLevel> levels, IReadOnlyList<PayrollRunApprovalRow> history,
        IReadOnlyDictionary<int, string> roleNames, int userId, IReadOnlyCollection<int> userRoleIds, bool mayApprove)
    {
        string RoleName(int id) => roleNames.TryGetValue(id, out var name) ? name : "";
        var calculated = run.Status == PayrollStatus.Calculated;
        var signatures = PayrollApprovalChain.Signatures(levels, history, run.ApprovalRound);
        var next = calculated ? PayrollApprovalChain.Next(levels, signatures) : null;

        IReadOnlyList<PayrollApprovalStepDto> steps;
        if (run.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
        {
            // As it was signed, even if the chain has changed since.
            steps = history.Where(h => h.Round == run.ApprovalRound && h.Action == PayrollApprovalAction.Approved)
                .OrderBy(h => h.Level)
                .Select(h => new PayrollApprovalStepDto(h.Level, h.LevelName, RoleName(h.RoleId), StepStatus.Signed, h.UserName, h.ActedAt))
                .ToList();
        }
        else
        {
            steps = levels.OrderBy(l => l.Level).Select(l => signatures.TryGetValue(l.Level, out var s)
                    ? new PayrollApprovalStepDto(l.Level, l.Name, RoleName(l.RoleId), StepStatus.Signed, s.UserName, s.ActedAt)
                    : new PayrollApprovalStepDto(l.Level, l.Name, RoleName(l.RoleId), next?.Level == l.Level ? StepStatus.Waiting : StepStatus.Later, null, null))
                .ToList();
        }

        var canApprove = false;
        string? reason = null;
        if (calculated && mayApprove)
        {
            var turn = PayrollApprovalChain.TurnOf(levels, signatures, userId, userRoleIds);
            canApprove = turn.CanSign;
            reason = turn.Reason;
        }

        var canSendBack = calculated && mayApprove && levels.Count > 0 && PayrollApprovalChain.CanSendBack(levels, userRoleIds);
        var past = history.OrderByDescending(h => h.ActedAt)
            .Select(h => new PayrollApprovalHistoryDto(h.Action.ToString(), h.Level, h.LevelName, h.UserName, h.ActedAt, h.Comment))
            .ToList();
        return new PayrollRunApprovalsDto(steps, next?.Name, canApprove, canSendBack, reason, past);
    }
}
