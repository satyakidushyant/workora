using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Salary arrears owed for months paid before a revision.</summary>
public interface ISalaryArrearRepository : IRepository<SalaryArrear>
{
    /// <summary>The company's unpaid arrears of months before <paramref name="beforePeriod"/> (year × 12 + month), approved before <paramref name="approvedBefore"/>.</summary>
    Task<List<SalaryArrear>> GetPayableAsync(int companyId, int beforePeriod, DateTimeOffset approvedBefore, CancellationToken cancellationToken = default);

    /// <summary>The arrears a payroll run paid.</summary>
    Task<List<SalaryArrear>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default);

    /// <summary>The arrears worked out against a month of the company.</summary>
    Task<List<SalaryArrear>> GetForMonthAsync(int companyId, int year, int month, CancellationToken cancellationToken = default);
}
