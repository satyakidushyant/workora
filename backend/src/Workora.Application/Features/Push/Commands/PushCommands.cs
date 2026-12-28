using MediatR;
using Workora.Application.Features.Push.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Push.Commands;

/// <summary>Turns push on for the browser that sends this (its PushSubscription).</summary>
public sealed record SubscribePushCommand(string? Endpoint, string? P256dh, string? Auth, string? Label) : IRequest<ApiResponse<PushDeviceDto>>;

/// <summary>Turns push off for one of the person's devices.</summary>
public sealed record RemovePushDeviceCommand(Guid Id) : IRequest<ApiResponse<bool>>;

/// <summary>Turns push off for the browser with this push address (the person's own row only).</summary>
public sealed record UnsubscribePushCommand(string? Endpoint) : IRequest<ApiResponse<bool>>;

/// <summary>Sends a test notification to the person's devices.</summary>
public sealed record SendTestPushCommand : IRequest<ApiResponse<int>>;
