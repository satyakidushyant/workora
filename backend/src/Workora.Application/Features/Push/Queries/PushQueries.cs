using MediatR;
using Workora.Application.Features.Push.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Push.Queries;

/// <summary>Whether push can be used and the key to subscribe with.</summary>
public sealed record GetPushConfigQuery : IRequest<ApiResponse<PushConfigDto>>;

/// <summary>The signed-in person's devices.</summary>
public sealed record GetMyPushDevicesQuery : IRequest<ApiResponse<IReadOnlyList<PushDeviceDto>>>;
