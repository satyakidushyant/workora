using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Drafts an offer for a candidate in interviews.</summary>
public record CreateOfferCommand(int CandidateId, int DesignationId, decimal OfferedSalary, DateOnly JoiningDate, string? Notes)
    : IRequest<ApiResponse<CandidateDetailDto>>;
