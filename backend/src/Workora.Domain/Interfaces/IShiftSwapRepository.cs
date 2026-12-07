using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Shift swap requests.
/// </summary>
public interface IShiftSwapRepository : IRepository<ShiftSwap>
{
    /// <summary>The company's requests, newest first; optionally one state, or those an employee asked or was asked.</summary>
    Task<List<ShiftSwap>> GetForCompanyAsync(int companyId, ShiftSwapStatus? status, int? employeeId, CancellationToken cancellationToken = default);

    /// <summary>One request of the company, with both employees and shifts.</summary>
    Task<ShiftSwap?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default);

    /// <summary>The employees with an open request (as either side) on the day.</summary>
    Task<HashSet<int>> GetEmployeesWithOpenSwapAsync(int companyId, DateOnly date, CancellationToken cancellationToken = default);
}
