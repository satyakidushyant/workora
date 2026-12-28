using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Changes a checklist item (onboardings already started keep their copy).</summary>
public record UpdateChecklistItemCommand(Guid Id, string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, int DueDays, OnboardingDocument? DocumentType)
    : IRequest<ApiResponse<ChecklistItemDto>>;
