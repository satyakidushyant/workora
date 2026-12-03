using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to register a candidate's acceptance of an employment offer.
/// </summary>
public record AcceptJobOfferCommand(int Id) : IRequest<ApiResponse<JobOfferDto>>;
