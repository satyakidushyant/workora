using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Reviews by status in one cycle.</summary>
public record CycleCounts(int Total, int SelfReview, int ManagerReview, int ReadyToFinalize, int Finalized);

/// <summary>Whose reviews or goals a user sees: everything in the company, or those of the people they manage.</summary>
public record PerformanceScope(int CompanyId, bool All, int? ManagerEmployeeId);

/// <summary>Review cycles, appraisals and goals.</summary>
public interface IPerformanceRepository : IRepository<Appraisal>
{
    /// <summary>Adds a cycle.</summary>
    Task AddCycleAsync(PerformanceCycle cycle, CancellationToken cancellationToken = default);

    /// <summary>A cycle, tracked.</summary>
    Task<PerformanceCycle?> GetCycleAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Cycles of a company, newest first, with counts.</summary>
    Task<IReadOnlyList<(PerformanceCycle Cycle, CycleCounts Counts)>> GetCyclesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Counts of one cycle.</summary>
    Task<CycleCounts> CountCycleAsync(int cycleId, CancellationToken cancellationToken = default);

    /// <summary>Another cycle of the company already has this name.</summary>
    Task<bool> CycleNameExistsAsync(int companyId, string name, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>An appraisal with cycle, employee and reviewer, tracked.</summary>
    Task<Appraisal?> GetAppraisalAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Every appraisal of a cycle, by employee name.</summary>
    Task<IReadOnlyList<Appraisal>> GetCycleAppraisalsAsync(int cycleId, CancellationToken cancellationToken = default);

    /// <summary>Appraisals a user may see, filtered and paged.</summary>
    Task<(IReadOnlyList<Appraisal> Items, int TotalCount)> GetAppraisalsPagedAsync(PerformanceScope scope, int? cycleId, AppraisalStatus? status,
        string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>An employee's own appraisals, newest cycle first.</summary>
    Task<IReadOnlyList<Appraisal>> GetEmployeeAppraisalsAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Employees already in a cycle.</summary>
    Task<HashSet<int>> GetCycleEmployeeIdsAsync(int cycleId, CancellationToken cancellationToken = default);

    /// <summary>Current employees of a company who had joined by a date.</summary>
    Task<IReadOnlyList<Employee>> GetEligibleEmployeesAsync(int companyId, DateOnly joinedBy, CancellationToken cancellationToken = default);

    /// <summary>Adds appraisals.</summary>
    Task AddAppraisalsAsync(IEnumerable<Appraisal> appraisals, CancellationToken cancellationToken = default);

    /// <summary>Adds a goal.</summary>
    Task AddGoalAsync(Goal goal, CancellationToken cancellationToken = default);

    /// <summary>A goal with its employee, tracked.</summary>
    Task<Goal?> GetGoalAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>An employee's goals, open first.</summary>
    Task<IReadOnlyList<Goal>> GetEmployeeGoalsAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Goals a user may see, filtered and paged.</summary>
    Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetGoalsPagedAsync(PerformanceScope scope, int? employeeId, GoalStatus? status,
        string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
