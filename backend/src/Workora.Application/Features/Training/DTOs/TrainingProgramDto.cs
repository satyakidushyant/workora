using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Training.DTOs;

/// <summary>A training program with its seat and feedback numbers.</summary>
public record TrainingProgramDto(Guid Id, string Title, string? Description, TrainingCategory Category, TrainingMode Mode, string TrainerName,
    string? Location, DateOnly StartDate, DateOnly EndDate, int? Capacity, bool AllowSelfEnrol, TrainingProgramStatus Status,
    DateTimeOffset? CompletedAt, string? CancelReason, int Enrolled, int? SeatsLeft, int Completed, decimal? AverageRating, int FeedbackCount)
{
    /// <summary>Maps a program (enrolments loaded).</summary>
    public static TrainingProgramDto From(TrainingProgram p) => new(p.Uuid, p.Title, p.Description, p.Category, p.Mode, p.TrainerName,
        p.Location, p.StartDate, p.EndDate, p.Capacity, p.AllowSelfEnrol, p.Status,
        p.CompletedAt, p.CancelReason, p.SeatsTaken, p.SeatsLeft, p.CompletedCount, p.AverageRating, p.FeedbackCount);
}
