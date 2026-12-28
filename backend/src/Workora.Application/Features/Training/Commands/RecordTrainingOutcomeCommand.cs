using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Records whether an employee completed a program, with an optional score.</summary>
public record RecordTrainingOutcomeCommand(Guid EnrollmentId, bool Completed, int? Score) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
