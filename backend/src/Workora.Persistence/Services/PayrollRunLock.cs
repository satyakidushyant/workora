using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence.Services;

/// <summary>
/// PostgreSQL transaction-scoped advisory lock on a company's payroll month (<c>pg_try_advisory_xact_lock</c>). It is taken
/// inside the command transaction and released when that transaction commits or rolls back, on every API instance.
/// </summary>
public sealed class PayrollRunLock : IPayrollRunLock
{
    private readonly AppDbContext _db;

    /// <summary>Initializes a new instance of the <see cref="PayrollRunLock"/> class.</summary>
    public PayrollRunLock(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task AcquireAsync(int companyId, int year, int month, CancellationToken cancellationToken)
    {
        await _db.EnsureTransactionAsync(cancellationToken);
        var (companyKey, periodKey) = PayrollLockKey.For(companyId, year, month);
        var taken = await _db.Database
            .SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock({companyKey}, {periodKey}) AS \"Value\"")
            .SingleAsync(cancellationToken);
        if (!taken)
        {
            throw new ConflictException(ErrorCodes.PayrollRunBusy, PayrollMessages.RunIsBusy);
        }
    }

    /// <inheritdoc />
    public async Task AcquireForRunAsync(int payrollRunId, CancellationToken cancellationToken)
    {
        var period = await _db.PayrollRuns.AsNoTracking()
            .Where(r => r.Id == payrollRunId)
            .Select(r => new { r.CompanyId, r.PeriodYear, r.PeriodMonth })
            .FirstOrDefaultAsync(cancellationToken);
        if (period != null)
        {
            await AcquireAsync(period.CompanyId, period.PeriodYear, period.PeriodMonth, cancellationToken);
        }
    }
}
