using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Assets and their hand-overs.</summary>
public interface IAssetRepository : IRepository<Asset>
{
    /// <summary>A page of the company's assets with their open hand-over; <paramref name="holderEmployeeId"/> keeps those an employee has now.</summary>
    Task<(IReadOnlyList<Asset> Items, int TotalCount)> GetPagedAsync(int companyId, AssetStatus? status, string? category,
        int? holderEmployeeId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>How many of the company's assets are in each status.</summary>
    Task<IReadOnlyDictionary<AssetStatus, int>> CountByStatusAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>The asset with every hand-over and its employee (tracked).</summary>
    Task<Asset?> GetWithAssignmentsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Whether another asset of the company already has the tag.</summary>
    Task<bool> TagExistsAsync(int companyId, string assetTag, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>Categories in use in the company, sorted.</summary>
    Task<IReadOnlyList<string>> GetCategoriesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>An employee's hand-overs with their asset, open ones first, newest first.</summary>
    Task<IReadOnlyList<AssetAssignment>> GetAssignmentsByEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Repairs of a company's assets, newest first, with their asset: only open ones, or those sent in a year.
    /// </summary>
    Task<IReadOnlyList<AssetRepair>> GetRepairsAsync(int companyId, bool openOnly, int? year, int max, CancellationToken cancellationToken = default);
}
