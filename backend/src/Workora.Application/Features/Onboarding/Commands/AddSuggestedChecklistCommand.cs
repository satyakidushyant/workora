using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Adds the suggested items (documents, IT, admin, HR and manager tasks) the checklist does not have yet.</summary>
public record AddSuggestedChecklistCommand : IRequest<ApiResponse<IReadOnlyList<ChecklistItemDto>>>;
