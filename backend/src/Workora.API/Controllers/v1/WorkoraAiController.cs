using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Application.Features.WorkoraAI.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for the Workora AI assistant (FR-36.1, FR-36.4 to FR-36.6). Every answer is read through the same handlers, module checks and
/// permissions as the matching API call; questions go to Claude only when an Anthropic API key is configured.
/// </summary>
[ApiController]
[Route("api/v1/ai")]
[RequiresModule(ModuleCodes.WorkoraAi)]
[Authorize]
public class WorkoraAiController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorkoraAiController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public WorkoraAiController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Assistant
    /// <summary>
    /// Gets what the caller may ask about: the topics their company's plan and their permissions allow, and whether Claude answers.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the topics and whether Claude is on.</returns>
    [HttpGet("options")]
    public async Task<ApiResponse<AssistantOptionsDto>> GetOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAssistantOptionsQuery(), cancellationToken);

    /// <summary>
    /// Asks the assistant a question about the caller's leave, attendance, payslip, documents, tasks, or the company's policies and holidays.
    /// </summary>
    /// <param name="command">The question and, for Claude, the earlier messages of the conversation.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the answer, its topic, who wrote it and the figures behind it.</returns>
    [HttpPost("ask")]
    public async Task<ApiResponse<AssistantAnswerDto>> Ask([FromBody] AskAssistantCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
