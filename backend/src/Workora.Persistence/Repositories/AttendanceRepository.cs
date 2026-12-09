using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for attendance logs and corrections.
/// </summary>
public class AttendanceRepository : GenericRepository<AttendanceRecord>, IAttendanceRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AttendanceRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public AttendanceRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<AttendanceRecord?> GetByDateAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Shift)
            .Include(a => a.Corrections)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == date, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceRecord>> GetAbsencesAsync(int companyId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceRecord>()
            .AsNoTracking()
            .Where(a => a.Employee.CompanyId == companyId && a.AttendanceDate >= startDate && a.AttendanceDate <= endDate
                && (a.Status == AttendanceStatus.Absent || a.Status == AttendanceStatus.HalfDay))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(int employeeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceRecord>()
            .AsNoTracking()
            .Include(a => a.Shift)
            .Where(a => a.EmployeeId == employeeId && a.AttendanceDate >= startDate && a.AttendanceDate <= endDate)
            .OrderByDescending(a => a.AttendanceDate)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceCorrection>> GetCorrectionsPagedAsync(int pageNumber, int pageSize, CorrectionStatus? status = null, int? companyId = null, int? employeeId = null, CorrectionQueue? queue = null, CancellationToken cancellationToken = default)
    {
        var query = InQueue(_dbContext.Set<AttendanceCorrection>()
            .AsNoTracking()
            .Include(c => c.AttendanceRecord)
            .ThenInclude(a => a.Employee)
            .AsQueryable(), queue);

        if (companyId.HasValue)
        {
            var cid = companyId.Value;
            query = query.Where(c => c.AttendanceRecord.Employee.CompanyId == cid);
        }

        if (employeeId.HasValue)
        {
            query = query.Where(c => c.AttendanceRecord.EmployeeId == employeeId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetCorrectionsCountAsync(CorrectionStatus? status = null, int? companyId = null, int? employeeId = null, CorrectionQueue? queue = null, CancellationToken cancellationToken = default)
    {
        var query = InQueue(_dbContext.Set<AttendanceCorrection>()
            .AsNoTracking()
            .Include(c => c.AttendanceRecord)
            .ThenInclude(a => a.Employee)
            .AsQueryable(), queue);

        if (companyId.HasValue)
        {
            var cid = companyId.Value;
            query = query.Where(c => c.AttendanceRecord.Employee.CompanyId == cid);
        }

        if (employeeId.HasValue)
        {
            query = query.Where(c => c.AttendanceRecord.EmployeeId == employeeId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

    /// <summary>Only the corrections the reviewer can act on, when a queue is given.</summary>
    private static IQueryable<AttendanceCorrection> InQueue(IQueryable<AttendanceCorrection> query, CorrectionQueue? queue)
    {
        if (queue == null)
        {
            return query;
        }

        var manager = queue.ManagerEmployeeId;
        var hr = queue.Hr;
        var self = queue.ReviewerEmployeeId;
        return query.Where(c =>
            (self == null || c.AttendanceRecord.EmployeeId != self)
            && ((hr && (c.Status == CorrectionStatus.Pending || c.Status == CorrectionStatus.ManagerApproved))
                || (manager != null && c.Status == CorrectionStatus.Pending && c.AttendanceRecord.Employee.ManagerId == manager)));
    }

    /// <inheritdoc />
    public async Task<AttendanceRecord?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<AttendanceCorrection?> GetCorrectionByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceCorrection>()
            .Include(c => c.AttendanceRecord)
            .ThenInclude(a => a.Employee)
            .ThenInclude(e => e.Branch)
            .Include(c => c.AttendanceRecord)
            .ThenInclude(a => a.Shift)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddCorrectionAsync(AttendanceCorrection correction, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AttendanceCorrection>().AddAsync(correction, cancellationToken);
    }

    /// <inheritdoc />
    public async Task BulkAddAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<AttendanceRecord>().AddRangeAsync(records, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceRecord>> GetForEmployeesOnDateAsync(IReadOnlyCollection<int> employeeIds, DateOnly date, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<AttendanceRecord>()
            .AsNoTracking()
            .Include(a => a.Shift)
            .Where(a => employeeIds.Contains(a.EmployeeId) && a.AttendanceDate == date)
            .ToListAsync(cancellationToken);
    }
}
