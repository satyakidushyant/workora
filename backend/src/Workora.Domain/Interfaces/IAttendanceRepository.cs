using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for attendance tracking and correction operations.
/// </summary>
public interface IAttendanceRepository : IRepository<AttendanceRecord>
{
    /// <summary>
    /// Gets an attendance record for an employee on a specific date.
    /// </summary>
    Task<AttendanceRecord?> GetByDateAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>
    /// A company's attendance marked absent or half day between two dates (read only).
    /// </summary>
    Task<IReadOnlyList<AttendanceRecord>> GetAbsencesAsync(int companyId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets attendance history for an employee within a date range.
    /// </summary>
    Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(int employeeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of attendance corrections with optional status and company filters.
    /// </summary>
    Task<IReadOnlyList<AttendanceCorrection>> GetCorrectionsPagedAsync(int pageNumber, int pageSize, CorrectionStatus? status = null, int? companyId = null, int? employeeId = null, CorrectionQueue? queue = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total count of corrections matching filters.
    /// </summary>
    Task<int> GetCorrectionsCountAsync(CorrectionStatus? status = null, int? companyId = null, int? employeeId = null, CorrectionQueue? queue = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific attendance correction request by ID.
    /// </summary>
    Task<AttendanceCorrection?> GetCorrectionByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Gets an attendance record with its employee.</summary>
    Task<AttendanceRecord?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an attendance correction request.
    /// </summary>
    Task AddCorrectionAsync(AttendanceCorrection correction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bulk imports attendance records.
    /// </summary>
    Task BulkAddAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the records of the given employees for one day, with the shift.
    /// </summary>
    Task<IReadOnlyList<AttendanceRecord>> GetForEmployeesOnDateAsync(IReadOnlyCollection<int> employeeIds, DateOnly date, CancellationToken cancellationToken = default);
}
