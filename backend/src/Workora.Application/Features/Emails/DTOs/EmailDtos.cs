using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Emails.DTOs;

/// <summary>
/// The company's sender name and reply-to; empty means the default (the company's name and contact email). <c>Delivery</c> says how
/// emails leave this Workora: <c>Smtp</c>, <c>Pickup</c> or <c>Log</c> (not delivered).
/// </summary>
public sealed record EmailSettingsDto(string? FromName, string? ReplyTo, string DefaultFromName, string? DefaultReplyTo, string Delivery);

/// <summary>One kind of email the company may word itself, with its wording now, Workora's wording and the placeholders it knows.</summary>
public sealed record EmailTemplateDto(EmailKind Kind, string Name, string Description, string Subject, string Body, bool IsCustom,
    string DefaultSubject, string DefaultBody, IReadOnlyList<string> Placeholders, bool NeedsLink, DateTimeOffset? UpdatedAt);

/// <summary>A filled email with sample values.</summary>
public sealed record EmailPreviewDto(string Subject, string Html, string Text, string FromName, string? ReplyTo);

/// <summary>An email in the log, without its body.</summary>
public sealed record OutboundEmailDto(Guid Id, EmailKind Kind, string To, string? ToName, string Subject, EmailStatus Status, int Attempts,
    DateTimeOffset QueuedAt, DateTimeOffset? SentAt, DateTimeOffset? NextAttemptAt, string? LastError, bool CanRetry)
{
    /// <summary>Maps an email.</summary>
    public static OutboundEmailDto From(OutboundEmail e) => new(e.Uuid, e.Kind, e.ToAddress, e.ToName, e.Subject, e.Status, e.Attempts, e.QueuedAt,
        e.SentAt, e.IsPending ? e.NextAttemptAt : null, e.LastError, e.Status == EmailStatus.Failed && e.HtmlBody.Length > 0);
}

/// <summary>A page of the email log.</summary>
public sealed record OutboundEmailPageDto(IReadOnlyList<OutboundEmailDto> Items, int TotalCount, int PageNumber, int PageSize);
