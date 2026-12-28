using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Text messages waiting to be sent and the log of sent ones (FR-37.2).</summary>
public interface ISmsOutboxRepository : IRepository<OutboundSms>
{
    /// <summary>Pending texts whose next attempt is due, oldest first.</summary>
    Task<List<OutboundSms>> GetDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default);

    /// <summary>One of a company's texts, tracked.</summary>
    Task<OutboundSms?> GetForCompanyAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>A page of a company's texts, newest first.</summary>
    Task<(List<OutboundSms> Items, int Total)> GetPagedAsync(int companyId, SmsStatus? status, string? search, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes sent and failed texts queued before this time.</summary>
    Task<int> PurgeAsync(DateTimeOffset before, CancellationToken cancellationToken = default);

    /// <summary>A company's active employees, and how many of them have a mobile number.</summary>
    Task<(int Employees, int WithNumber)> CountNumbersAsync(int companyId, CancellationToken cancellationToken = default);
}
