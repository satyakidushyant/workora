using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.TextMessages.Commands;
using Workora.Application.Features.TextMessages.DTOs;
using Workora.Application.Features.TextMessages.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>The active company's text messages: whether they go out, a test text and the log (FR-37.2).</summary>
[ApiController]
[Route("api/v1/text-messages")]
[RequiresModule(ModuleCodes.Notifications)]
[Authorize(Policy = PolicyNames.Settings.Manage)]
public class TextMessagesController : ControllerBase
{
    private readonly IMediator _mediator;

    public TextMessagesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Status

    /// <summary>Whether notifications are texted, how texts leave and how many employees have a mobile number.</summary>
    [HttpGet("status")]
    public async Task<ApiResponse<SmsStatusDto>> GetStatus(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSmsStatusQuery(), cancellationToken);

    /// <summary>Queues a test text to a mobile number.</summary>
    [HttpPost("test")]
    public async Task<ApiResponse<OutboundSmsDto>> SendTest([FromBody] SendTestSmsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Log

    /// <summary>The company's texts, newest first, without their words.</summary>
    [HttpGet]
    public async Task<ApiResponse<OutboundSmsPageDto>> GetLog([FromQuery] GetSmsLogQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>Sends a failed text again.</summary>
    [HttpPost("{id:guid}/retry")]
    public async Task<ApiResponse<OutboundSmsDto>> Retry(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RetrySmsCommand(id), cancellationToken);

    #endregion
}
