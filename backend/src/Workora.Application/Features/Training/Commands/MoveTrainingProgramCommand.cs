using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Announces, marks as held or cancels a program (a reason is needed to cancel).</summary>
public record MoveTrainingProgramCommand(Guid Id, TrainingProgramMove Move, string? Reason = null) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
