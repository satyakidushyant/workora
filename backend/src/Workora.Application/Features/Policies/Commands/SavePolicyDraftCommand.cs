using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Changes the draft version's text, what changed and when it takes effect (today when empty).</summary>
public record SavePolicyDraftCommand(Guid Id, string? Content, string? ChangeNote, DateOnly? EffectiveDate) : IRequest<ApiResponse<PolicyDetailDto>>;
