using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Changes a draft offer.</summary>
public record UpdateOfferCommand(Guid Id, Guid DesignationId, decimal OfferedSalary, DateOnly JoiningDate, string? Notes)
    : IRequest<ApiResponse<CandidateDetailDto>>;
