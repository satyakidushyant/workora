using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for holidays.
/// </summary>
public interface IHolidayRepository : IRepository<Holiday>
{
    /// <summary>
    /// Gets a year's holidays, by date. With a branch, only the company-wide holidays and that branch's.
    /// </summary>
    Task<IReadOnlyList<Holiday>> GetHolidaysAsync(int year, int? branchId = null, int? companyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a holiday with its branch.
    /// </summary>
    Task<Holiday?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a holiday on the same date for some of the same people: a company-wide holiday clashes with any holiday that day,
    /// a branch holiday with a company-wide one or one of the same branch.
    /// </summary>
    Task<Holiday?> FindClashAsync(int companyId, DateOnly date, int? branchId, int? excludeId, CancellationToken cancellationToken = default);
}
