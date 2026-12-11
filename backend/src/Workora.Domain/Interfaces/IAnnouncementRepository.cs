using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Company announcements.</summary>
public interface IAnnouncementRepository : IGenericRepository<Announcement>
{
    /// <summary>An announcement of the company, with its branch.</summary>
    /// <param name="uuid">The announcement's uuid.</param>
    /// <param name="companyId">The company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The announcement, or null.</returns>
    Task<Announcement?> GetWithBranchAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>An announcement of the company, tracked for a change.</summary>
    /// <param name="uuid">The announcement's uuid.</param>
    /// <param name="companyId">The company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The announcement, or null.</returns>
    Task<Announcement?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's announcements, past ones included, with their branch; the latest start first.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="pageNumber">The 1-based page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page and the total count.</returns>
    Task<(IReadOnlyList<Announcement> Items, int TotalCount)> GetPagedAsync(int companyId, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's announcements current on <paramref name="today"/> for someone of <paramref name="branchId"/> (null: company-wide
    /// ones only), with their branch, pinned first, then the latest start (see <see cref="Announcement.CurrentFor"/>).
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="today">The day.</param>
    /// <param name="branchId">The person's branch, or null.</param>
    /// <param name="take">Most to return.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The current announcements.</returns>
    Task<IReadOnlyList<Announcement>> GetCurrentAsync(int companyId, DateOnly today, int? branchId, int take, CancellationToken cancellationToken = default);
}
