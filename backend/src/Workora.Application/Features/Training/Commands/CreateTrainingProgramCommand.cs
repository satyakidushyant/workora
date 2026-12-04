using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Creates a draft training program in the active company.</summary>
public record CreateTrainingProgramCommand(string Title, string? Description, TrainingCategory Category, TrainingMode Mode, string TrainerName,
    string? Location, DateOnly StartDate, DateOnly EndDate, int? Capacity, bool AllowSelfEnrol) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
