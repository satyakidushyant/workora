using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to formally dispatch a job offer to a candidate.
/// </summary>
public record SendJobOfferCommand(int Id) : IRequest<ApiResponse<JobOfferDto>>;
