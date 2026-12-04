using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// One employee's seat in a training program. Enrolled → Completed or NotCompleted (HR records it, and may change it);
/// Enrolled → Withdrawn (and back when nominated again). The employee rates a completed program once.
/// </summary>
public class TrainingEnrollment : TenantEntity, ICompanyScoped
{
    /// <summary>The program's company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The program.</summary>
    public int TrainingProgramId { get; private set; }

    /// <summary>Navigation property to the program.</summary>
    public TrainingProgram TrainingProgram { get; private set; } = null!;

    /// <summary>The employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Navigation property to the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Where they stand.</summary>
    public TrainingEnrollmentStatus Status { get; private set; } = TrainingEnrollmentStatus.Enrolled;

    /// <summary>Who nominated them; null when they signed up themselves.</summary>
    public string? NominatedByName { get; private set; }

    /// <summary>When they got the seat.</summary>
    public DateTimeOffset EnrolledAt { get; private set; }

    /// <summary>When the outcome was recorded.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Score from 0 to 100, if the program had one.</summary>
    public int? Score { get; private set; }

    /// <summary>The employee's rating of the program, 1 to 5.</summary>
    public int? Rating { get; private set; }

    /// <summary>The employee's comments on the program.</summary>
    public string? Feedback { get; private set; }

    /// <summary>When the employee gave feedback.</summary>
    public DateTimeOffset? FeedbackAt { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private TrainingEnrollment() { }

    /// <summary>Gives an employee a seat.</summary>
    internal static TrainingEnrollment Create(int companyId, int employeeId, string? nominatedByName, DateTimeOffset at) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        NominatedByName = nominatedByName,
        EnrolledAt = at.ToUniversalTime(),
        Status = TrainingEnrollmentStatus.Enrolled,
        IsActive = true
    };

    /// <summary>Gives a withdrawn employee their seat back.</summary>
    internal void Rejoin(string? nominatedByName, DateTimeOffset at)
    {
        if (Status != TrainingEnrollmentStatus.Withdrawn) throw new DomainException(TrainingMessages.AlreadyEnrolled);
        Status = TrainingEnrollmentStatus.Enrolled;
        NominatedByName = nominatedByName;
        EnrolledAt = at.ToUniversalTime();
    }

    /// <summary>Gives up the seat.</summary>
    public void Withdraw()
    {
        if (Status != TrainingEnrollmentStatus.Enrolled) throw new DomainException(TrainingMessages.ActionNotAllowed);
        Status = TrainingEnrollmentStatus.Withdrawn;
    }

    /// <summary>Records whether they completed it, with an optional score. Can be changed later.</summary>
    public void RecordOutcome(bool completed, int? score, DateTimeOffset at)
    {
        if (Status == TrainingEnrollmentStatus.Withdrawn) throw new DomainException(TrainingMessages.ActionNotAllowed);
        if (score is < TrainingLimits.ScoreMin or > TrainingLimits.ScoreMax) throw new DomainException(TrainingMessages.ScoreRange);
        Status = completed ? TrainingEnrollmentStatus.Completed : TrainingEnrollmentStatus.NotCompleted;
        Score = completed ? score : null;
        CompletedAt = at.ToUniversalTime();
        if (!completed)
        {
            Rating = null;
            Feedback = null;
            FeedbackAt = null;
        }
    }

    /// <summary>The employee rates a completed program, once.</summary>
    public void GiveFeedback(int rating, string? comment, DateTimeOffset at)
    {
        if (Status != TrainingEnrollmentStatus.Completed || Rating.HasValue) throw new DomainException(TrainingMessages.ActionNotAllowed);
        if (rating is < TrainingLimits.RatingMin or > TrainingLimits.RatingMax) throw new DomainException(TrainingMessages.RatingRange);
        Rating = rating;
        Feedback = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        FeedbackAt = at.ToUniversalTime();
    }
}
