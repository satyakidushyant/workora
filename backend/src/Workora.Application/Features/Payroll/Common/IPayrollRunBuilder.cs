using Workora.Domain.Entities;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Fills a payroll run with one payslip per employee of the run's company (or of its branch, for a branch run) who was employed in the month and has
/// a salary structure assigned for it, including approved overtime, approved expense claims and due loan
/// instalments. Used when a run is created and recalculated, and to check a run is still current before approval.
/// </summary>
public interface IPayrollRunBuilder
{
    /// <summary>
    /// Recalculates every payslip of <paramref name="run"/> (not saved; the caller saves).
    /// </summary>
    /// <returns>The employees employed in the month who have no salary assigned (and so get no payslip).</returns>
    Task<int> BuildAsync(PayrollRun run, CancellationToken cancellationToken);

    /// <summary>
    /// Works out the run's payslips without changing it.
    /// </summary>
    Task<PayrollRunBuilder.Calculation> CalculateAsync(PayrollRun run, CancellationToken cancellationToken);
}
