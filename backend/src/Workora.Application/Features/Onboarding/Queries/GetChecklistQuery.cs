using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>The active company's onboarding checklist.</summary>
public record GetChecklistQuery : IRequest<ApiResponse<IReadOnlyList<ChecklistItemDto>>>;
