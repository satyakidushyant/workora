using Workora.Application.Features.Training.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Training.DTOs;

/// <summary>One employee's seat in a program.</summary>
public record TrainingEnrollmentDto(Guid Id, Guid EmployeeId, string EmployeeName, string EmployeeCode, string? DepartmentName,
    TrainingEnrollmentStatus Status, string? NominatedByName, DateTimeOffset EnrolledAt, DateTimeOffset? CompletedAt, int? Score,
    int? Rating, string? Feedback, DateTimeOffset? FeedbackAt, bool IsMine, TrainingEnrollmentActionsDto Actions)
{
    /// <summary>Maps an enrolment (employee and department loaded).</summary>
    public static TrainingEnrollmentDto From(TrainingEnrollment e, TrainingActor actor, TrainingEnrollmentActionsDto actions)
    {
        var employee = e.Employee;
        var mine = actor.EmployeeId == e.EmployeeId;
        // Comments are for HR and the author; others see only the rating.
        var feedback = actor.SeesAll || mine ? e.Feedback : null;
        return new TrainingEnrollmentDto(e.Uuid, employee.Uuid, $"{employee.FirstName} {employee.LastName}".Trim(), employee.EmployeeCode,
            employee.Department?.Name, e.Status, e.NominatedByName, e.EnrolledAt, e.CompletedAt, e.Score,
            e.Rating, feedback, e.FeedbackAt, mine, actions);
    }
}
