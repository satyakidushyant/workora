using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to resend job offer dispatch email.
/// </summary>
public record ResendOfferLetterCommand(int OfferId) : IRequest<ApiResponse<bool>>;
