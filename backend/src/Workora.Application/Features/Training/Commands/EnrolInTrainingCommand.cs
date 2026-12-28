using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>The caller signs up for an open program.</summary>
public record EnrolInTrainingCommand(Guid ProgramId) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
