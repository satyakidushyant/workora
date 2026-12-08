using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A step taken on a payroll run in its approval chain (FR-28.3): a level signed, or the run sent back with a reason. Entries are never
/// changed; a signature counts only in the run's current <see cref="PayrollRun.ApprovalRound"/>, so calculating the run again, sending it
/// back or cancelling it starts the chain over while keeping the history.
/// </summary>
public class PayrollRunApproval : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company of the run.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the run.</summary>
    public int PayrollRunId { get; private set; }

    /// <summary>Gets the run's approval round the step was taken in.</summary>
    public int Round { get; private set; }

    /// <summary>Gets what was done.</summary>
    public PayrollApprovalAction Action { get; private set; }

    /// <summary>Gets the level signed (for a send-back, the level that was waiting).</summary>
    public int Level { get; private set; }

    /// <summary>Gets the level's name at the time.</summary>
    public string LevelName { get; private set; } = null!;

    /// <summary>Gets the level's role at the time; a signature counts only while the level still has this role.</summary>
    public int RoleId { get; private set; }

    /// <summary>Gets the user who acted.</summary>
    public int UserId { get; private set; }

    /// <summary>Gets when.</summary>
    public DateTimeOffset ActedAt { get; private set; }

    /// <summary>Gets the reason given for a send-back.</summary>
    public string? Comment { get; private set; }

    private PayrollRunApproval() { }

    /// <summary>A level signed.</summary>
    public static PayrollRunApproval Signed(PayrollRun run, PayrollApprovalLevel level, int userId, DateTimeOffset at) =>
        Create(run, PayrollApprovalAction.Approved, level, userId, at, null);

    /// <summary>The run sent back while <paramref name="waiting"/> was the level to sign.</summary>
    public static PayrollRunApproval SentBack(PayrollRun run, PayrollApprovalLevel waiting, int userId, DateTimeOffset at, string reason) =>
        Create(run, PayrollApprovalAction.SentBack, waiting, userId, at, reason.Trim());

    private static PayrollRunApproval Create(PayrollRun run, PayrollApprovalAction action, PayrollApprovalLevel level, int userId, DateTimeOffset at,
        string? comment) => new()
    {
        CompanyId = run.CompanyId,
        PayrollRunId = run.Id,
        Round = run.ApprovalRound,
        Action = action,
        Level = level.Level,
        LevelName = level.Name,
        RoleId = level.RoleId,
        UserId = userId,
        ActedAt = at,
        Comment = comment,
        IsActive = true
    };
}
