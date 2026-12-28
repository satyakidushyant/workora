using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>An organization's archived audit months.</summary>
public interface IAuditArchiveRepository : IRepository<AuditArchive>
{
    /// <summary>The tenant's archives, newest month first.</summary>
    Task<IReadOnlyList<AuditArchive>> GetAllAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>One of the tenant's archives, or null.</summary>
    Task<AuditArchive?> GetAsync(int tenantId, Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>Whether the tenant already has an archive of this month.</summary>
    Task<bool> ExistsAsync(int tenantId, int year, int month, CancellationToken cancellationToken = default);
}
