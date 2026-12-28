using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.TextMessages.DTOs;

/// <summary>Whether texts go out for the active company, and how many employees can get them.</summary>
public sealed record SmsStatusDto(bool Enabled, string Delivery, int Employees, int EmployeesWithNumber);

/// <summary>A text in the log, without its words.</summary>
public sealed record OutboundSmsDto(Guid Id, SmsKind Kind, string To, string? ToName, string Title, SmsStatus Status, int Attempts,
    DateTimeOffset QueuedAt, DateTimeOffset? SentAt, DateTimeOffset? NextAttemptAt, string? LastError, bool CanRetry)
{
    public static OutboundSmsDto From(OutboundSms s) => new(s.Uuid, s.Kind, s.ToNumber, s.ToName, s.Title, s.Status, s.Attempts, s.QueuedAt,
        s.SentAt, s.IsPending ? s.NextAttemptAt : null, s.LastError, s.CanRetry);
}

/// <summary>A page of the text log.</summary>
public sealed record OutboundSmsPageDto(IReadOnlyList<OutboundSmsDto> Items, int TotalCount, int PageNumber, int PageSize);
