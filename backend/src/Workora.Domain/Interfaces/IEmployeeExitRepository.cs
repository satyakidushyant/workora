using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Resignations and exits.</summary>
public interface IEmployeeExitRepository : IRepository<EmployeeExit>
{
    /// <summary>The company's exits, newest first, with the employee and department and the clearance steps.</summary>
    Task<List<EmployeeExit>> GetForCompanyAsync(int companyId, ExitStatus? status, CancellationToken cancellationToken = default);

    /// <summary>One exit of the company with the employee and the clearance steps.</summary>
    Task<EmployeeExit?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default);

    /// <summary>The employee's latest exit with its clearance steps.</summary>
    Task<EmployeeExit?> GetLatestForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Whether the employee has an exit submitted or in clearance.</summary>
    Task<bool> HasOpenAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>The assets each of these employees still holds (assigned and not returned).</summary>
    Task<List<AssetAssignment>> GetAssetsOutAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default);

    /// <summary>The company's employees who have not left, with their departments.</summary>
    Task<List<Employee>> GetCurrentEmployeesAsync(int companyId, CancellationToken cancellationToken = default);
}
