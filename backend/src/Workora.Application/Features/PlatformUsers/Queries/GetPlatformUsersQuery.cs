using MediatR;
using Workora.Application.Features.PlatformUsers.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.PlatformUsers.Queries;

/// <summary>Workora staff accounts, optionally by name or email and by state.</summary>
public sealed record GetPlatformUsersQuery(string? Search = null, bool? IsActive = null) : IRequest<ApiResponse<IReadOnlyList<PlatformUserDto>>>;
