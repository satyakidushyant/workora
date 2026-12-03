using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Adds a recruiter's note to a candidate's timeline.</summary>
public record AddCandidateNoteCommand(int Id, string Body) : IRequest<ApiResponse<CandidateDetailDto>>;
