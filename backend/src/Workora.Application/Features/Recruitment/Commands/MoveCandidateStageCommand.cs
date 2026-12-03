using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to move a candidate across recruitment pipeline stages.
/// </summary>
public record MoveCandidateStageCommand(
    int Id,
    CandidateStage Stage) : IRequest<ApiResponse<CandidateDto>>;
