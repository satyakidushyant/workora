using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Training.Common;

/// <summary>The signed-in user as far as training goes.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="Name">Their name, recorded on the nominations they make.</param>
/// <param name="CanView">Holds training.view: sees the company's announced programs (not drafts, not other people's enrolments).</param>
/// <param name="CanManage">Holds training.manage: runs programs, nominates anyone and records outcomes.</param>
/// <param name="ReportIds">Employees who report to them directly.</param>
public record TrainingActor(int? EmployeeId, string Name, bool CanView, bool CanManage, IReadOnlySet<int> ReportIds)
{
    /// <summary>Sees every program (drafts included) and every enrolment of the company.</summary>
    public bool SeesAll => CanManage;

    /// <summary>The enrolment is theirs or one of their reports'.</summary>
    public bool IsOwnOrReport(TrainingEnrollment e) => e.EmployeeId == EmployeeId || ReportIds.Contains(e.EmployeeId);

    /// <summary>May see the enrolment.</summary>
    public bool SeesEnrollment(TrainingEnrollment e) => SeesAll || IsOwnOrReport(e);

    /// <summary>
    /// May open the program: HR always; once it is announced, holders of training.view, people in it or with a report in it,
    /// managers (to nominate) and employees it takes sign-ups from.
    /// </summary>
    public bool CanSee(TrainingProgram p) => SeesAll || (p.Status != TrainingProgramStatus.Draft
        && (CanView
            || p.Enrollments.Any(e => e.Status != TrainingEnrollmentStatus.Withdrawn && IsOwnOrReport(e))
            || (p.Status == TrainingProgramStatus.Open && (ReportIds.Count > 0 || (EmployeeId.HasValue && p.AllowSelfEnrol)))));

    /// <summary>Allowed changes to a program.</summary>
    public TrainingProgramActionsDto Actions(TrainingProgram p, DateOnly today)
    {
        var manager = ReportIds.Count > 0 && p.Status == TrainingProgramStatus.Open;
        var signUp = EmployeeId.HasValue && p.TakesSignUps(today) && p.LiveEnrollmentOf(EmployeeId.Value) == null && p.SeatsLeft != 0;
        return new TrainingProgramActionsDto(
            Edit: CanManage && p.IsOpen,
            Publish: CanManage && p.Status == TrainingProgramStatus.Draft,
            Complete: CanManage && p.Status == TrainingProgramStatus.Open && today >= p.StartDate,
            Cancel: CanManage && p.IsOpen,
            Nominate: p.IsOpen && today <= p.EndDate && (CanManage || manager) && p.SeatsLeft != 0,
            Enrol: signUp);
    }

    /// <summary>Allowed changes to one enrolment.</summary>
    public TrainingEnrollmentActionsDto Actions(TrainingProgram p, TrainingEnrollment e, DateOnly today)
    {
        var enrolled = e.Status == TrainingEnrollmentStatus.Enrolled && p.IsOpen;
        return new TrainingEnrollmentActionsDto(
            Withdraw: enrolled && (CanManage || (IsOwnOrReport(e) && today < p.StartDate)),
            RecordOutcome: CanManage && e.Status != TrainingEnrollmentStatus.Withdrawn
                && p.Status is TrainingProgramStatus.Open or TrainingProgramStatus.Completed && today >= p.StartDate,
            GiveFeedback: e.EmployeeId == EmployeeId && e.Status == TrainingEnrollmentStatus.Completed && e.Rating == null);
    }
}
