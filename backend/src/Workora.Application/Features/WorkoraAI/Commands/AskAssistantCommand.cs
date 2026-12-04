using MediatR;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.WorkoraAI.Commands;

/// <summary>Asks the assistant a question (FR-36.1); answers come from the caller's own data, checked like the API (FR-36.4).</summary>
/// <param name="Question">The question.</param>
/// <param name="History">Earlier messages of the conversation, oldest first; used only by Claude.</param>
public record AskAssistantCommand(string Question, IReadOnlyList<AssistantTurnDto>? History = null) : IRequest<ApiResponse<AssistantAnswerDto>>;
