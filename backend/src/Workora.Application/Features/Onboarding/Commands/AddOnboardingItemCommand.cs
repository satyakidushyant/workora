using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Adds an item to one employee's onboarding.</summary>
public record AddOnboardingItemCommand(Guid OnboardingId, string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, DateOnly DueDate, OnboardingDocument? DocumentType)
    : IRequest<ApiResponse<OnboardingDetailDto>>;
