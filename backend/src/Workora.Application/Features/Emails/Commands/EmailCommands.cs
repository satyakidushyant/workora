using MediatR;
using Workora.Application.Features.Emails.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Emails.Commands;

/// <summary>Sets the active company's sender name and reply-to; empty goes back to the default.</summary>
public sealed record UpdateEmailSettingsCommand(string? FromName, string? ReplyTo) : IRequest<ApiResponse<EmailSettingsDto>>;

/// <summary>Sends the caller a test email from the active company.</summary>
public sealed record SendTestEmailCommand : IRequest<ApiResponse<OutboundEmailDto>>;

/// <summary>Sets the active company's wording of a kind of email.</summary>
public sealed record UpdateEmailTemplateCommand(EmailKind Kind, string Subject, string Body) : IRequest<ApiResponse<EmailTemplateDto>>;

/// <summary>Goes back to Workora's wording of a kind of email.</summary>
public sealed record ResetEmailTemplateCommand(EmailKind Kind) : IRequest<ApiResponse<EmailTemplateDto>>;

/// <summary>Fills wording with sample values, as the email would look from the active company.</summary>
public sealed record PreviewEmailTemplateCommand(EmailKind Kind, string Subject, string Body) : IRequest<ApiResponse<EmailPreviewDto>>;

/// <summary>Sends a failed email of the active company again.</summary>
public sealed record RetryEmailCommand(Guid Id) : IRequest<ApiResponse<OutboundEmailDto>>;
