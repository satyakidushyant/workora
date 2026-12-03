using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for employee loans and their repayment schedules.
/// </summary>
public interface ILoanRepository : IRepository<LoanRecord>
{
    /// <summary>Gets a loan with its employee and schedule (tracked).</summary>
    Task<LoanRecord?> GetWithSchedulesAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Gets an employee's loans with their schedules, newest first.</summary>
    Task<List<LoanRecord>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Pages through a company's loans.</summary>
    Task<(IReadOnlyList<LoanRecord> Items, int TotalCount)> GetPagedAsync(
        int companyId, LoanStatus? status, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Unpaid instalments of a company's active loans due on or before <paramref name="upTo"/>, with their loans (tracked).</summary>
    Task<List<LoanEmiSchedule>> GetDueEmisAsync(int companyId, DateOnly upTo, CancellationToken cancellationToken = default);

    /// <summary>Instalments recovered by a payroll run, with their loans (tracked).</summary>
    Task<List<LoanEmiSchedule>> GetEmisPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default);
}
