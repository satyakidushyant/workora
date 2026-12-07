using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Leave encashment requests.</summary>
public interface ILeaveEncashmentRepository : IRepository<LeaveEncashment>
{
    /// <summary>A company's requests, newest first, with employee and leave type; one employee's when given.</summary>
    Task<List<LeaveEncashment>> GetForCompanyAsync(int companyId, LeaveEncashmentStatus? status, int? employeeId, CancellationToken cancellationToken = default);

    /// <summary>A request of the company, with employee and leave type.</summary>
    Task<LeaveEncashment?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default);

    /// <summary>An employee's requests of a year that are pending or approved.</summary>
    Task<List<LeaveEncashment>> GetStandingAsync(int employeeId, int year, CancellationToken cancellationToken = default);

    /// <summary>Approved requests of the company not yet paid, decided before <paramref name="before"/>.</summary>
    Task<List<LeaveEncashment>> GetPayableAsync(int companyId, DateTimeOffset before, CancellationToken cancellationToken = default);

    /// <summary>Requests paid by a payroll run.</summary>
    Task<List<LeaveEncashment>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default);
}
