using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for field visits and location pings. <c>managerId</c> limits rows to that manager's direct reports.
/// </summary>
public interface IFieldVisitRepository : IRepository<FieldVisit>
{
    /// <summary>Gets a visit with its employee, signature and photos.</summary>
    Task<FieldVisit?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Gets the employee's open visit, if any.</summary>
    Task<FieldVisit?> GetOpenVisitAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Gets the visits checked in between two times, with their employees, oldest first.</summary>
    Task<List<FieldVisit>> GetVisitsAsync(int companyId, int? managerId, int? employeeId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a page of visits, newest first, with the total count and kilometres of all matching visits.</summary>
    Task<(List<FieldVisit> Items, int Total, decimal Km)> GetVisitsPagedAsync(int companyId, int? managerId, int? employeeId,
        DateTimeOffset from, DateTimeOffset to, string? search, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Gets the pings taken between two times, with their employees, oldest first.</summary>
    Task<List<FieldGpsPing>> GetPingsAsync(int companyId, int? managerId, int? employeeId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Stores pings.</summary>
    Task AddPingsAsync(IEnumerable<FieldGpsPing> pings, CancellationToken cancellationToken = default);
}
