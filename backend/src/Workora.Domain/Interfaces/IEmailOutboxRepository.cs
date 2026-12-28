using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Repository for the email outbox.</summary>
public interface IEmailOutboxRepository : IRepository<OutboundEmail>
{
    /// <summary>Gets up to <paramref name="take"/> pending emails due by <paramref name="now"/>, oldest first, tracked.</summary>
    Task<List<OutboundEmail>> GetDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default);

    /// <summary>Gets a company's email, tracked.</summary>
    Task<OutboundEmail?> GetForCompanyAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of a company's emails, newest first, with the total.</summary>
    Task<(List<OutboundEmail> Items, int Total)> GetPagedAsync(int companyId, EmailStatus? status, string? search, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes sent and failed emails queued before <paramref name="before"/>; returns how many.</summary>
    Task<int> PurgeAsync(DateTimeOffset before, CancellationToken cancellationToken = default);
}

/// <summary>Repository for companies' email wording.</summary>
public interface IEmailTemplateRepository : IRepository<EmailTemplate>
{
    /// <summary>Gets a company's wording for a kind of email, tracked.</summary>
    Task<EmailTemplate?> GetAsync(int companyId, EmailKind kind, CancellationToken cancellationToken = default);

    /// <summary>Gets all of a company's wording.</summary>
    Task<List<EmailTemplate>> ListAsync(int companyId, CancellationToken cancellationToken = default);
}
