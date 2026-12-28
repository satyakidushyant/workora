using MediatR;
using Workora.Application.Features.TextMessages.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.TextMessages.Commands;

/// <summary>Queues a test text to a mobile number.</summary>
public sealed record SendTestSmsCommand(string? To) : IRequest<ApiResponse<OutboundSmsDto>>;

/// <summary>Sends a failed text again.</summary>
public sealed record RetrySmsCommand(Guid Id) : IRequest<ApiResponse<OutboundSmsDto>>;
