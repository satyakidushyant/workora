using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Reports saved from the report builder.</summary>
public interface ISavedReportRepository : IRepository<SavedReport>
{
    /// <summary>The user's own reports and those shared in the company, by name, with their owners' names.</summary>
    Task<List<(SavedReport Report, string OwnerName)>> GetVisibleAsync(int companyId, int userId, CancellationToken cancellationToken = default);

    /// <summary>A report of the company, or null.</summary>
    Task<SavedReport?> GetInCompanyAsync(int companyId, Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>Whether the owner already has another report of this name in the company (case ignored).</summary>
    Task<bool> NameTakenAsync(int companyId, int ownerUserId, string name, int? exceptId, CancellationToken cancellationToken = default);
}
