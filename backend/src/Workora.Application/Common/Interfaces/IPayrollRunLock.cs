namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Serialises changes to one company's payroll (NFR-SEC.6, NFR-PERF.1). It covers the whole company, not one month: two months
/// approved together would both settle the same expense claim, loan instalment, overtime, encashment or arrears. The lock is held
/// until the command's transaction ends; a second request for the same company meanwhile gets 409 instead of waiting.
/// </summary>
public interface IPayrollRunLock
{
    /// <summary>Locks company <paramref name="companyId"/>'s payroll, or throws a conflict if it is taken.</summary>
    Task AcquireAsync(int companyId, CancellationToken cancellationToken);

    /// <summary>Locks the payroll of the company payroll run <paramref name="payrollRunId"/> belongs to; does nothing when there is no such run.</summary>
    Task AcquireForRunAsync(int payrollRunId, CancellationToken cancellationToken);
}

/// <summary>A command that changes an existing payroll run; it runs under its company's payroll lock.</summary>
public interface IPayrollRunCommand
{
    /// <summary>Gets the uuid of the payroll run the command changes.</summary>
    Guid LockedRunId { get; }
}

/// <summary>
/// A command that creates a payroll run, or whose result depends on which runs are approved (a salary revision's arrears, closing
/// a financial year); it runs under the company's payroll lock.
/// </summary>
public interface IPayrollCompanyCommand
{
    /// <summary>Gets the company's uuid, or null for the active company.</summary>
    Guid? LockedCompanyId { get; }
}

/// <summary>The advisory-lock key of a company's payroll.</summary>
public static class PayrollLockKey
{
    /// <summary>The second key: negative, so it cannot clash with other uses of the two-key form.</summary>
    private const int Payroll = -1;

    /// <summary>Two 32-bit keys for <c>pg_try_advisory_xact_lock(int, int)</c>: the company, and payroll.</summary>
    public static (int CompanyKey, int PayrollKey) For(int companyId) => (companyId, Payroll);
}
