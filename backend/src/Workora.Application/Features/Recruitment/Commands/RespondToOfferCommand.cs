using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>The candidate accepts or declines through their offer link (no sign-in).</summary>
public record RespondToOfferCommand(string Token, bool Accept, string? Reason) : IRequest<ApiResponse<OfferLetterDto>>;
