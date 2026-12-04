using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// The company onboarding checklist and the onboardings of new joiners (with their items).
/// </summary>
public interface IOnboardingRepository : IRepository<Onboarding>
{
    /// <summary>The company's checklist (items not removed), in order.</summary>
    Task<IReadOnlyList<OnboardingChecklist>> GetChecklistAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>A checklist item, tracked.</summary>
    Task<OnboardingChecklist?> GetChecklistItemAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Adds a checklist item.</summary>
    Task AddChecklistItemAsync(OnboardingChecklist item, CancellationToken cancellationToken = default);

    /// <summary>The sort order after the last item of the company's checklist.</summary>
    Task<int> NextChecklistSortOrderAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>An onboarding with the employee (department, designation) and its items, tracked.</summary>
    Task<Onboarding?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The employee's onboarding that is not cancelled, else the latest cancelled one, tracked.</summary>
    Task<Onboarding?> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Whether the employee has an onboarding that is not cancelled.</summary>
    Task<bool> HasLiveAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>The onboarding id of an item.</summary>
    Task<int?> GetOnboardingIdOfItemAsync(int itemId, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's onboardings: in progress first (earliest joining first), then completed and cancelled (newest first).</summary>
    Task<(IReadOnlyList<Onboarding> Items, int TotalCount)> GetPagedAsync(int companyId, OnboardingStatus? status, bool overdueOnly, string? searchTerm, DateOnly today, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Onboardings in progress, those with an overdue item, documents waiting for a check, and onboardings completed since a date.</summary>
    Task<(int InProgress, int Overdue, int DocumentsToCheck, int CompletedSince)> CountAsync(int companyId, DateOnly today, DateTimeOffset since, CancellationToken cancellationToken = default);
}
