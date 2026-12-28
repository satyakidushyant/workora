using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Adds a candidate to an open job posting.</summary>
public record AddCandidateCommand(Guid JobPostingId, string FirstName, string LastName, string Email, string? Phone, string? Source, string? ResumeUrl)
    : IRequest<ApiResponse<CandidateDetailDto>>;
