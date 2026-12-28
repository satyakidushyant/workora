using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Publishes the draft, archives, restores, or discards the draft of a new version.</summary>
public record MovePolicyCommand(Guid Id, PolicyMove Move) : IRequest<ApiResponse<PolicyDetailDto>>;
