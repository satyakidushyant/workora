namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Serialises changes to one company's payroll for one month (NFR-SEC.6, NFR-PERF.1). The lock is held until the command's
/// transaction ends; a second request for the same company and month meanwhile gets 409 instead of waiting.
/// </summary>
public interface IPayrollRunLock
{
    /// <summary>Locks company <paramref name="companyId"/>'s payroll for the month, or throws a conflict if it is taken.</summary>
    Task AcquireAsync(int companyId, int year, int month, CancellationToken cancellationToken);

    /// <summary>Locks the month of payroll run <paramref name="payrollRunId"/>; does nothing when there is no such run.</summary>
    Task AcquireForRunAsync(int payrollRunId, CancellationToken cancellationToken);
}

/// <summary>A command that changes an existing payroll run; it runs under that run's month lock.</summary>
public interface IPayrollRunCommand
{
    /// <summary>Gets the uuid of the payroll run the command changes.</summary>
    Guid LockedRunId { get; }
}

/// <summary>A command that creates a payroll run for a month; it runs under that month's lock.</summary>
public interface IPayrollPeriodCommand
{
    /// <summary>Gets the company's uuid, or null for the active company.</summary>
    Guid? LockedCompanyId { get; }

    /// <summary>Gets the year.</summary>
    int PeriodYear { get; }

    /// <summary>Gets the month.</summary>
    int PeriodMonth { get; }
}

/// <summary>The advisory-lock key of a company's payroll month.</summary>
public static class PayrollLockKey
{
    /// <summary>
    /// Two 32-bit keys for <c>pg_try_advisory_xact_lock(int, int)</c>: the company, and the period as a negative yyyymm so it
    /// cannot clash with other uses of the two-key form.
    /// </summary>
    public static (int CompanyKey, int PeriodKey) For(int companyId, int year, int month) => (companyId, -(year * 100 + month));
}
