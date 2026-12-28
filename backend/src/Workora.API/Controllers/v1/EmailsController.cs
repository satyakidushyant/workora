using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Emails.Commands;
using Workora.Application.Features.Emails.DTOs;
using Workora.Application.Features.Emails.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The active company's email (FR-37.2, FR-37.4): its sender name and reply-to, its wording of notification and offer-letter emails, a
/// test email and the log of emails sent, with failed ones sent again. For holders of <c>settings.manage</c>.
/// </summary>
[ApiController]
[Route("api/v1/emails")]
[RequiresModule(ModuleCodes.Notifications)]
[Authorize(Policy = PolicyNames.Settings.Manage)]
public class EmailsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmailsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public EmailsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets the sender name and reply-to (empty: the company's name and contact email) and how emails leave this Workora.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings.</returns>
    [HttpGet("settings")]
    public async Task<ApiResponse<EmailSettingsDto>> GetSettings(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmailSettingsQuery(), cancellationToken);

    /// <summary>
    /// Sets the sender name and reply-to; leave one empty for the default.
    /// </summary>
    /// <param name="command">The sender name and reply-to address.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings.</returns>
    [HttpPut("settings")]
    public async Task<ApiResponse<EmailSettingsDto>> UpdateSettings([FromBody] UpdateEmailSettingsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Sends the caller a test email from the company.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The queued email.</returns>
    [HttpPost("test")]
    public async Task<ApiResponse<OutboundEmailDto>> SendTest(CancellationToken cancellationToken = default)
        => await _mediator.Send(new SendTestEmailCommand(), cancellationToken);

    /// <summary>
    /// Gets the emails the company may word itself, with the wording now, Workora's wording and the placeholders.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The wording.</returns>
    [HttpGet("templates")]
    public async Task<ApiResponse<IReadOnlyList<EmailTemplateDto>>> GetTemplates(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmailTemplatesQuery(), cancellationToken);

    /// <summary>
    /// Sets the company's wording of an email (3 offer letter, 4 notifications). Only known placeholders may be used, and an email with
    /// a link must keep <c>{{link}}</c>.
    /// </summary>
    /// <param name="kind">The kind of email.</param>
    /// <param name="body">Subject and plain-text body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The wording.</returns>
    [HttpPut("templates/{kind}")]
    public async Task<ApiResponse<EmailTemplateDto>> UpdateTemplate(EmailKind kind, [FromBody] EmailWordingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateEmailTemplateCommand(kind, body.Subject ?? string.Empty, body.Body ?? string.Empty), cancellationToken);

    /// <summary>
    /// Goes back to Workora's wording of an email.
    /// </summary>
    /// <param name="kind">The kind of email.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Workora's wording.</returns>
    [HttpDelete("templates/{kind}")]
    public async Task<ApiResponse<EmailTemplateDto>> ResetTemplate(EmailKind kind, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ResetEmailTemplateCommand(kind), cancellationToken);

    /// <summary>
    /// Shows wording filled with sample values, as it would be sent from the company.
    /// </summary>
    /// <param name="kind">The kind of email.</param>
    /// <param name="body">Subject and plain-text body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The subject, HTML and text.</returns>
    [HttpPost("templates/{kind}/preview")]
    public async Task<ApiResponse<EmailPreviewDto>> PreviewTemplate(EmailKind kind, [FromBody] EmailWordingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new PreviewEmailTemplateCommand(kind, body.Subject ?? string.Empty, body.Body ?? string.Empty), cancellationToken);

    /// <summary>
    /// Gets a page of the company's emails, newest first, without their bodies.
    /// </summary>
    /// <param name="query">Status (1 waiting, 2 sent, 3 failed), search (address, name or subject), page and page size (at most 100).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The emails.</returns>
    [HttpGet]
    public async Task<ApiResponse<OutboundEmailPageDto>> GetEmails([FromQuery] GetEmailsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Sends a failed email again.
    /// </summary>
    /// <param name="id">The email.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The email.</returns>
    [HttpPost("{id:guid}/retry")]
    public async Task<ApiResponse<OutboundEmailDto>> Retry(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RetryEmailCommand(id), cancellationToken);
}

/// <summary>A subject and plain-text body of an email's wording.</summary>
public sealed class EmailWordingRequest
{
    /// <summary>The subject.</summary>
    public string? Subject { get; set; }

    /// <summary>The plain-text body, with placeholders such as <c>{{name}}</c>.</summary>
    public string? Body { get; set; }
}
