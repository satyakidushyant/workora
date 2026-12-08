using MediatR;
using Workora.Application.Features.Emails.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Emails.Queries;

/// <summary>Gets the active company's email settings.</summary>
public sealed record GetEmailSettingsQuery : IRequest<ApiResponse<EmailSettingsDto>>;

/// <summary>Gets the kinds of email the active company may word itself.</summary>
public sealed record GetEmailTemplatesQuery : IRequest<ApiResponse<IReadOnlyList<EmailTemplateDto>>>;

/// <summary>Gets a page of the active company's emails, newest first.</summary>
public sealed record GetEmailsQuery(EmailStatus? Status = null, string? SearchTerm = null, int PageNumber = 1, int PageSize = 20)
    : IRequest<ApiResponse<OutboundEmailPageDto>>;
