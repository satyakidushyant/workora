using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Gives up a seat: the employee or their manager before the start, HR any time while it is open.</summary>
public record WithdrawFromTrainingCommand(int EnrollmentId) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
