using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// The rules of a company's payroll approval chain (FR-28.3). Levels are signed in order by people holding each level's role; one person
/// signs at most one level of a run; the last signature approves the run. A signature counts only in the run's current round and while its
/// level still has the same role, so a level given another role must be signed again.
/// </summary>
public static class PayrollApprovalChain
{
    /// <summary>What a user may do next on a calculated run.</summary>
    /// <param name="Level">The level to sign next; null when the chain is empty or all levels are signed.</param>
    /// <param name="IsLast">Whether signing <paramref name="Level"/> approves the run.</param>
    /// <param name="CanSign">Whether the user may sign it.</param>
    /// <param name="Reason">Why the user may not sign it.</param>
    public sealed record Turn(PayrollApprovalLevel? Level, bool IsLast, bool CanSign, string? Reason);

    /// <summary>The signatures of the run's current round that still count, by level.</summary>
    public static IReadOnlyDictionary<int, PayrollRunApprovalRow> Signatures(IReadOnlyList<PayrollApprovalLevel> levels,
        IEnumerable<PayrollRunApprovalRow> history, int round)
    {
        var byLevel = levels.ToDictionary(l => l.Level);
        var result = new Dictionary<int, PayrollRunApprovalRow>();
        foreach (var step in history.Where(h => h.Round == round && h.Action == PayrollApprovalAction.Approved))
        {
            if (byLevel.TryGetValue(step.Level, out var level) && level.RoleId == step.RoleId) result[step.Level] = step;
        }

        return result;
    }

    /// <summary>The first level not signed yet, or null.</summary>
    public static PayrollApprovalLevel? Next(IReadOnlyList<PayrollApprovalLevel> levels, IReadOnlyDictionary<int, PayrollRunApprovalRow> signatures) =>
        levels.OrderBy(l => l.Level).FirstOrDefault(l => !signatures.ContainsKey(l.Level));

    /// <summary>Whose turn it is and whether this user may sign.</summary>
    public static Turn TurnOf(IReadOnlyList<PayrollApprovalLevel> levels, IReadOnlyDictionary<int, PayrollRunApprovalRow> signatures, int userId,
        IReadOnlyCollection<int> userRoleIds)
    {
        var next = Next(levels, signatures);
        if (next == null) return new Turn(null, true, true, null);
        var isLast = levels.Count(l => !signatures.ContainsKey(l.Level)) == 1;
        if (!userRoleIds.Contains(next.RoleId))
        {
            return new Turn(next, isLast, false, string.Format(PayrollApprovalMessages.NotYourLevelFormat, next.Name));
        }

        if (signatures.Values.Any(s => s.UserId == userId))
        {
            return new Turn(next, isLast, false, PayrollApprovalMessages.AlreadySigned);
        }

        return new Turn(next, isLast, true, null);
    }

    /// <summary>Whether the user holds the role of any level, so may send the run back.</summary>
    public static bool CanSendBack(IReadOnlyList<PayrollApprovalLevel> levels, IReadOnlyCollection<int> userRoleIds) =>
        levels.Any(l => userRoleIds.Contains(l.RoleId));
}
