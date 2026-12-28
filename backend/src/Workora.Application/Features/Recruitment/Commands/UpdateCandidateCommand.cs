using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Changes a candidate's details.</summary>
public record UpdateCandidateCommand(Guid Id, string FirstName, string LastName, string Email, string? Phone, string? Source, string? ResumeUrl)
    : IRequest<ApiResponse<CandidateDetailDto>>;
