using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>The employee rates a program they completed.</summary>
public record GiveTrainingFeedbackCommand(Guid EnrollmentId, int Rating, string? Comment) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
