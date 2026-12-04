using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Creates a draft policy with its first version (effective today when no date is given).</summary>
public record CreatePolicyCommand(string Title, PolicyCategory Category, string? Summary, bool RequiresAcknowledgment, string? Content,
    DateOnly? EffectiveDate) : IRequest<ApiResponse<PolicyDetailDto>>;
