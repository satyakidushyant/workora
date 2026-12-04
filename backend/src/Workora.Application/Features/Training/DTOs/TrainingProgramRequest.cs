using Workora.Domain.Enums;

namespace Workora.Application.Features.Training.DTOs;

/// <summary>Body of creating or changing a program.</summary>
public record TrainingProgramRequest(string Title, string? Description, TrainingCategory Category, TrainingMode Mode, string TrainerName,
    string? Location, DateOnly StartDate, DateOnly EndDate, int? Capacity, bool AllowSelfEnrol);
