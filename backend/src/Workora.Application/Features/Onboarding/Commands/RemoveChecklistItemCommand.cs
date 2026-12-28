using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Takes an item out of the checklist.</summary>
public record RemoveChecklistItemCommand(Guid Id) : IRequest<ApiResponse<bool>>;
