using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for documents.
/// </summary>
public class DocumentRepository : GenericRepository<Document>, IDocumentRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public DocumentRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<Document?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Document>().Include(d => d.Employee).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<Document?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Document>().Include(d => d.Employee).FirstOrDefaultAsync(d => d.Uuid == uuid, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Document> Items, int TotalCount)> GetPagedAsync(int companyId, bool sharedOnly, bool companyOnly, int? employeeId,
        DocumentCategory? category, DocumentStatus? status, DocumentExpiryFilter? expiry, string? searchTerm, DateOnly today, int soonDays,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Document>().AsNoTracking().Where(d => d.CompanyId == companyId);
        if (sharedOnly) q = q.Where(d => d.EmployeeId == null && d.IsShared);
        else if (companyOnly) q = q.Where(d => d.EmployeeId == null);
        if (employeeId.HasValue) q = q.Where(d => d.EmployeeId == employeeId.Value);
        if (category.HasValue) q = q.Where(d => d.Category == category.Value);
        if (status.HasValue) q = q.Where(d => d.Status == status.Value);
        var soon = today.AddDays(soonDays);
        if (expiry == DocumentExpiryFilter.ExpiringSoon) q = q.Where(d => d.ExpiryDate >= today && d.ExpiryDate <= soon);
        else if (expiry == DocumentExpiryFilter.Expired) q = q.Where(d => d.ExpiryDate < today);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(d => d.Title.ToLower().Contains(term) || d.FileName.ToLower().Contains(term)
                || (d.Employee != null && ((d.Employee.FirstName + " " + d.Employee.LastName).ToLower().Contains(term) || d.Employee.EmployeeCode.ToLower().Contains(term))));
        }

        var total = await q.CountAsync(cancellationToken);
        // Expiring documents come first when filtering by expiry; otherwise the latest uploads.
        var ordered = expiry.HasValue
            ? q.OrderBy(d => d.ExpiryDate).ThenBy(d => d.Id)
            : q.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id);
        var items = await ordered
            .Include(d => d.Employee)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(int ToVerify, int ExpiringSoon, int Expired, int Total)> CountAsync(int companyId, DateOnly today, int soonDays, CancellationToken cancellationToken = default)
    {
        var documents = _dbContext.Set<Document>().AsNoTracking().Where(d => d.CompanyId == companyId);
        var soon = today.AddDays(soonDays);
        var toVerify = await documents.CountAsync(d => d.Status == DocumentStatus.Submitted, cancellationToken);
        var expiring = await documents.CountAsync(d => d.ExpiryDate >= today && d.ExpiryDate <= soon, cancellationToken);
        var expired = await documents.CountAsync(d => d.ExpiryDate < today, cancellationToken);
        var total = await documents.CountAsync(cancellationToken);
        return (toVerify, expiring, expired, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Document>> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Document>().AsNoTracking()
            .Where(d => d.EmployeeId == employeeId)
            .Include(d => d.Employee)
            .OrderBy(d => d.Category).ThenBy(d => d.Title).ThenBy(d => d.Id)
            .ToListAsync(cancellationToken);
}
