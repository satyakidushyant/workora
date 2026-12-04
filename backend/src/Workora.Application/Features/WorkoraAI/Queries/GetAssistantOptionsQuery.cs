using MediatR;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.WorkoraAI.Queries;

/// <summary>What the caller may ask the assistant about.</summary>
public record GetAssistantOptionsQuery : IRequest<ApiResponse<AssistantOptionsDto>>;
