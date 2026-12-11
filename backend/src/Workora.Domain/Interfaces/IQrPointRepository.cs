using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>QR points: gate screens with a changing check-in code (FR-17.6).</summary>
public interface IQrPointRepository : IGenericRepository<QrPoint>
{
    /// <summary>The point whose display key has this lookup part, with its branch (run in system scope: the key says which organization).</summary>
    /// <param name="keyPrefix">The lookup part.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point, or null.</returns>
    Task<QrPoint?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default);

    /// <summary>A point by its uuid, with its branch, in the current scope.</summary>
    /// <param name="uuid">The point's uuid.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point, or null.</returns>
    Task<QrPoint?> GetWithBranchAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>A point of the company, tracked for a change.</summary>
    /// <param name="uuid">The point's uuid.</param>
    /// <param name="companyId">The company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point, or null.</returns>
    Task<QrPoint?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>A company's points with their branch, by name.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The points.</returns>
    Task<List<QrPoint>> ListAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>How many points the company has.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The count.</returns>
    Task<int> CountAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Whether another point of the company has this name (case ignored).</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="name">The name.</param>
    /// <param name="excludeId">The point being changed, if any.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when the name is taken.</returns>
    Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>The latest check-in or check-out made by scanning each of these points.</summary>
    /// <param name="pointIds">The points.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The latest punch time per point that has one.</returns>
    Task<Dictionary<int, DateTimeOffset>> LastUsedAsync(IReadOnlyCollection<int> pointIds, CancellationToken cancellationToken = default);
}
