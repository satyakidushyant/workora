using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Opens, pauses, closes or reopens a job posting.</summary>
public record MoveJobPostingCommand(Guid Id, JobMove Move) : IRequest<ApiResponse<JobDetailDto>>;
