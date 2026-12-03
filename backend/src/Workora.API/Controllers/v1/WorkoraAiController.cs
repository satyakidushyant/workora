using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for the Workora Conversational AI Assistant.
/// </summary>
[ApiController]
[Route("api/v1/ai")]
[RequiresModule(ModuleCodes.WorkoraAi)]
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

    #region Workora AI
    /// <summary>
    /// Sends a natural language prompt or query to the Workora AI Assistant.
    /// </summary>
    /// <param name="command">The user prompt and context module.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Assistant reply, intent, and actionable recommendations.</returns>
    [HttpPost("ask")]
    [Authorize]
    public async Task<ApiResponse<AiAssistantResponseDto>> AskAssistant([FromBody] AskWorkoraAiAssistantCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
