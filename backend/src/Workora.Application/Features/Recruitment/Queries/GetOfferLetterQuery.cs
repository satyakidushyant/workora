using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>The offer letter behind a link (no sign-in).</summary>
public record GetOfferLetterQuery(string Token) : IRequest<ApiResponse<OfferLetterDto>>;
