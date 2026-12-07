using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>What the daily reminders read, and the reminders already sent (<c>sent_reminders</c>).</summary>
public interface IReminderRepository : IGenericRepository<SentReminder>
{
    /// <summary>The (subject, key) pairs of the company's reminders of this kind already sent for any of <paramref name="keys"/>.</summary>
    Task<IReadOnlySet<(int SubjectId, string Key)>> GetSentAsync(int companyId, ReminderKind kind, IReadOnlyCollection<string> keys,
        CancellationToken cancellationToken = default);

    /// <summary>The company's employees employed on <paramref name="day"/> (joined on or before it, not left before it).</summary>
    Task<IReadOnlyList<Employee>> GetEmployedOnAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>The company's attendance records of <paramref name="day"/>.</summary>
    Task<IReadOnlyList<AttendanceRecord>> GetAttendanceOnAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>Employees with leave on <paramref name="day"/> that is approved or still waiting for approval.</summary>
    Task<IReadOnlySet<int>> GetOnLeaveAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>Employees with an open attendance correction (pending, or approved by the manager) for <paramref name="day"/>.</summary>
    Task<IReadOnlySet<int>> GetOpenCorrectionsAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's documents (not rejected) expiring from <paramref name="from"/> to <paramref name="to"/>, with their employee; documents
    /// of employees who left before <paramref name="today"/> are left out.
    /// </summary>
    Task<IReadOnlyList<Document>> GetExpiringDocumentsAsync(int companyId, DateOnly from, DateOnly to, DateOnly today,
        CancellationToken cancellationToken = default);
}
