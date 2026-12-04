using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for training programs and their enrolments.
/// </summary>
public interface ITrainingRepository : IRepository<TrainingProgram>
{
    /// <summary>A program with its enrolments and their employees (department loaded), tracked.</summary>
    Task<TrainingProgram?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The program of an enrolment.</summary>
    Task<int?> GetProgramIdOfEnrollmentAsync(int enrollmentId, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's programs (enrolments loaded); drafts only with <paramref name="includeDrafts"/>.</summary>
    Task<(IReadOnlyList<TrainingProgram> Items, int TotalCount)> GetPagedAsync(int companyId, bool includeDrafts, TrainingProgramStatus? status, TrainingCategory? category,
        bool upcomingOnly, string? searchTerm, DateOnly today, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Headline numbers: announced and not started, running today, drafts, held since <paramref name="since"/>.</summary>
    Task<(int Upcoming, int Running, int Drafts, int CompletedSince)> CountAsync(int companyId, DateOnly today, DateOnly since, CancellationToken cancellationToken = default);

    /// <summary>Open programs of the company that take sign-ups and have not started (enrolments loaded).</summary>
    Task<IReadOnlyList<TrainingProgram>> GetSignUpsAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Programs in which the employee has an enrolment (enrolments and their employees loaded), latest first.</summary>
    Task<IReadOnlyList<TrainingProgram>> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ids of the company's employees who have not left, out of <paramref name="employeeIds"/> and the members of <paramref name="departmentId"/>.
    /// </summary>
    Task<IReadOnlyList<int>> GetEligibleEmployeeIdsAsync(int companyId, IReadOnlyCollection<int> employeeIds, int? departmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's employees who have not left (department loaded), by name, matching <paramref name="searchTerm"/>;
    /// only those in <paramref name="onlyIds"/> when given.
    /// </summary>
    Task<IReadOnlyList<Employee>> GetNomineesAsync(int companyId, IReadOnlyCollection<int>? onlyIds, string? searchTerm, int take, CancellationToken cancellationToken = default);
}
