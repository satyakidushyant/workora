using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Changes a program that is a draft or open.</summary>
public record UpdateTrainingProgramCommand(Guid Id, string Title, string? Description, TrainingCategory Category, TrainingMode Mode, string TrainerName,
    string? Location, DateOnly StartDate, DateOnly EndDate, int? Capacity, bool AllowSelfEnrol) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
