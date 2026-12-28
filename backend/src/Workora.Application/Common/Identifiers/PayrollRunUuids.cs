using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;

namespace Workora.Application.Common.Identifiers;

/// <summary>
/// The uuids of the payroll runs that paid a set of rows (FR-AC.17): overtime, claims, instalments, arrears and encashments hold only
/// the run's int key.
/// </summary>
public static class PayrollRunUuids
{
    /// <summary>Looks up the runs in one query.</summary>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="runIds">The rows' run keys; null for a row not paid yet.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The uuids by key.</returns>
    public static Task<IReadOnlyDictionary<int, Guid>> FindRunUuidsAsync(this IEntityIdResolver ids, IEnumerable<int?> runIds, CancellationToken cancellationToken) =>
        ids.FindUuidsAsync<PayrollRun>(runIds.OfType<int>().Distinct().ToList(), cancellationToken);

    /// <summary>
    /// The uuid of the run that paid a row, or null when it is not paid yet. A run that was not found gives an empty uuid, never null:
    /// the row must not look unpaid.
    /// </summary>
    /// <param name="runs">The uuids by key.</param>
    /// <param name="runId">The row's run key.</param>
    /// <returns>The uuid.</returns>
    public static Guid? PaidBy(this IReadOnlyDictionary<int, Guid> runs, int? runId) => runId is int id ? runs.GetValueOrDefault(id) : null;
}
