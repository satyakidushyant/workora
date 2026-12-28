using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for documents.
/// </summary>
public interface IDocumentRepository : IRepository<Document>
{
    /// <summary>A document with its employee, tracked.</summary>
    Task<Document?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A document by uuid with its employee, tracked; null when there is none the caller can see.</summary>
    Task<Document?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// A page of the company's documents (employees loaded), latest first.
    /// <paramref name="sharedOnly"/> limits it to company documents shown to everyone; <paramref name="companyOnly"/> to company documents.
    /// </summary>
    Task<(IReadOnlyList<Document> Items, int TotalCount)> GetPagedAsync(int companyId, bool sharedOnly, bool companyOnly, int? employeeId,
        DocumentCategory? category, DocumentStatus? status, DocumentExpiryFilter? expiry, string? searchTerm, DateOnly today, int soonDays,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Headline numbers: waiting for a check, expiring within <paramref name="soonDays"/> days, expired, all.</summary>
    Task<(int ToVerify, int ExpiringSoon, int Expired, int Total)> CountAsync(int companyId, DateOnly today, int soonDays, CancellationToken cancellationToken = default);

    /// <summary>The employee's documents (employee loaded), by category then title.</summary>
    Task<IReadOnlyList<Document>> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);
}
