using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Adds an item to the active company's onboarding checklist.</summary>
public record CreateChecklistItemCommand(string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, int DueDays, OnboardingDocument? DocumentType)
    : IRequest<ApiResponse<ChecklistItemDto>>;
