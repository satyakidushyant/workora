using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Changes a policy's title, category, summary and whether employees acknowledge it.</summary>
public record UpdatePolicyCommand(Guid Id, string Title, PolicyCategory Category, string? Summary, bool RequiresAcknowledgment)
    : IRequest<ApiResponse<PolicyDetailDto>>;
