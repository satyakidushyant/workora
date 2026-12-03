using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Sends, sends again (new link) or withdraws an offer.</summary>
public record MoveOfferCommand(int Id, OfferMove Move) : IRequest<ApiResponse<OfferLinkDto>>;
