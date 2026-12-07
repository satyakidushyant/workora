using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads for the daily reminders, and <c>sent_reminders</c>.</summary>
public class ReminderRepository : GenericRepository<SentReminder>, IReminderRepository
{
    /// <summary>Initializes a new instance of the <see cref="ReminderRepository"/> class.</summary>
    public ReminderRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlySet<(int SubjectId, string Key)>> GetSentAsync(int companyId, ReminderKind kind, IReadOnlyCollection<string> keys,
        CancellationToken cancellationToken = default)
    {
        if (keys.Count == 0) return new HashSet<(int, string)>();
        var rows = await _dbContext.Set<SentReminder>().AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.Kind == kind && keys.Contains(r.Key))
            .Select(r => new { r.SubjectId, r.Key })
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.SubjectId, r.Key)).ToHashSet();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetEmployedOnAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => e.CompanyId == companyId && e.HireDate <= day && (!e.TerminationDate.HasValue || e.TerminationDate.Value >= day))
            .OrderBy(e => e.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceRecord>> GetAttendanceOnAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendanceRecord>().AsNoTracking()
            .Where(a => a.AttendanceDate == day && a.Employee.CompanyId == companyId)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetOnLeaveAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<LeaveRequest>().AsNoTracking()
            .Where(l => l.StartDate <= day && l.EndDate >= day && l.Employee.CompanyId == companyId &&
                        (l.Status == LeaveRequestStatus.Approved || l.Status == LeaveRequestStatus.PendingManagerApproval ||
                         l.Status == LeaveRequestStatus.PendingHrApproval))
            .Select(l => l.EmployeeId)
            .ToListAsync(cancellationToken)).ToHashSet();

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetOpenCorrectionsAsync(int companyId, DateOnly day, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<AttendanceCorrection>().AsNoTracking()
            .Where(c => c.AttendanceRecord.AttendanceDate == day && c.AttendanceRecord.Employee.CompanyId == companyId &&
                        (c.Status == CorrectionStatus.Pending || c.Status == CorrectionStatus.ManagerApproved))
            .Select(c => c.AttendanceRecord.EmployeeId)
            .ToListAsync(cancellationToken)).ToHashSet();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Document>> GetExpiringDocumentsAsync(int companyId, DateOnly from, DateOnly to, DateOnly today,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Document>().AsNoTracking()
            .Include(d => d.Employee)
            .Where(d => d.CompanyId == companyId && d.Status != DocumentStatus.Rejected && d.ExpiryDate.HasValue &&
                        d.ExpiryDate.Value >= from && d.ExpiryDate.Value <= to &&
                        (d.Employee == null || !d.Employee.TerminationDate.HasValue || d.Employee.TerminationDate.Value >= today))
            .OrderBy(d => d.ExpiryDate).ThenBy(d => d.Id)
            .ToListAsync(cancellationToken);
}
