using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for expense claims.
/// </summary>
public interface IExpenseClaimRepository : IRepository<ExpenseClaim>
{
    /// <summary>Gets a claim with its employee (tracked).</summary>
    Task<ExpenseClaim?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Gets an employee's claims, newest first.</summary>
    Task<List<ExpenseClaim>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pages through a company's claims. With <paramref name="managerEmployeeId"/> only claims of that manager's
    /// direct reports are returned.
    /// </summary>
    Task<(IReadOnlyList<ExpenseClaim> Items, int TotalCount)> GetPagedAsync(
        int companyId, ExpenseStatus? status, ExpenseCategory? category, int? managerEmployeeId, string? searchTerm,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Claims of a company approved by finance and not yet paid (tracked).</summary>
    Task<List<ExpenseClaim>> GetPayableAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Claims paid by a payroll run (tracked).</summary>
    Task<List<ExpenseClaim>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The travel-allowance claims of a company's people for a month, rejected ones included (FR-27.3).
    /// </summary>
    Task<List<ExpenseClaim>> GetTravelClaimsAsync(int companyId, DateOnly month, IReadOnlyCollection<int> employeeIds,
        CancellationToken cancellationToken = default);
}
