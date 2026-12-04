using Workora.Application.Features.Training.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Training.DTOs;

/// <summary>A program with the enrolments the caller may see and what they may do.</summary>
public record TrainingProgramDetailDto(TrainingProgramDto Program, IReadOnlyList<TrainingEnrollmentDto> Enrollments, TrainingProgramActionsDto Actions,
    TrainingEnrollmentDto? Mine)
{
    /// <summary>Maps a program (enrolments, employees and departments loaded) for the actor.</summary>
    public static TrainingProgramDetailDto From(TrainingProgram p, TrainingActor actor, DateOnly today)
    {
        var enrollments = p.Enrollments
            .Where(actor.SeesEnrollment)
            .Where(e => e.Status != TrainingEnrollmentStatus.Withdrawn || actor.SeesAll)
            .OrderBy(e => e.Status == TrainingEnrollmentStatus.Withdrawn ? 1 : 0)
            .ThenBy(e => e.Employee.FirstName).ThenBy(e => e.Employee.LastName)
            .Select(e => TrainingEnrollmentDto.From(e, actor, actor.Actions(p, e, today)))
            .ToList();
        var mine = actor.EmployeeId.HasValue ? p.LiveEnrollmentOf(actor.EmployeeId.Value) : null;
        return new TrainingProgramDetailDto(TrainingProgramDto.From(p), enrollments, actor.Actions(p, today),
            mine == null ? null : TrainingEnrollmentDto.From(mine, actor, actor.Actions(p, mine, today)));
    }
}
