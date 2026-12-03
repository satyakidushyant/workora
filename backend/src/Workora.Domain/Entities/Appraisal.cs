using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Domain.Entities;

/// <summary>A review round (for example "H2 2026") in which chosen employees are appraised.</summary>
public class PerformanceCycle : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company the cycle belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Name, unique in the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>First day of the period being reviewed.</summary>
    public DateOnly PeriodStart { get; private set; }

    /// <summary>Last day of the period being reviewed.</summary>
    public DateOnly PeriodEnd { get; private set; }

    /// <summary>When the reviews should be done.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>Open or closed.</summary>
    public PerformanceCycleStatus Status { get; private set; } = PerformanceCycleStatus.Open;

    /// <summary>When it was closed.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    private PerformanceCycle() { }

    /// <summary>Reviews can still change.</summary>
    public bool IsOpen => Status == PerformanceCycleStatus.Open;

    /// <summary>Opens a cycle.</summary>
    public static PerformanceCycle Create(int companyId, string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        var cycle = new PerformanceCycle { CompanyId = companyId, IsActive = true };
        cycle.Set(name, periodStart, periodEnd, dueDate);
        return cycle;
    }

    /// <summary>Changes the name or dates of an open cycle.</summary>
    public void Edit(string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        EnsureOpen();
        Set(name, periodStart, periodEnd, dueDate);
    }

    /// <summary>Closes the cycle (the caller checks every review is final).</summary>
    public void Close(DateTimeOffset at)
    {
        EnsureOpen();
        Status = PerformanceCycleStatus.Closed;
        ClosedAt = at;
    }

    /// <summary>Throws when the cycle is closed.</summary>
    public void EnsureOpen()
    {
        if (!IsOpen) throw new DomainException("The cycle is closed.");
    }

    private void Set(string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Enter a name for the cycle.");
        if (periodEnd < periodStart) throw new DomainException("The period cannot end before it starts.");
        if (dueDate < periodStart) throw new DomainException("Reviews cannot be due before the period starts.");
        Name = name.Trim();
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        DueDate = dueDate;
    }
}

/// <summary>One employee's review in a cycle: self review, then manager review, then HR signs off the final rating.</summary>
public class Appraisal : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company (the cycle's).</summary>
    public int CompanyId { get; private set; }

    /// <summary>Cycle.</summary>
    public int CycleId { get; private set; }

    /// <summary>Cycle.</summary>
    public PerformanceCycle Cycle { get; private set; } = null!;

    /// <summary>Who is reviewed.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Who is reviewed.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Who writes the manager review; none means HR does.</summary>
    public int? ReviewerEmployeeId { get; private set; }

    /// <summary>Who writes the manager review.</summary>
    public Employee? Reviewer { get; private set; }

    /// <summary>Where the review is.</summary>
    public AppraisalStatus Status { get; private set; } = AppraisalStatus.PendingSelfReview;

    /// <summary>Employee's own rating, 1 to 5.</summary>
    public int? SelfReviewRating { get; private set; }

    /// <summary>Employee's own comments.</summary>
    public string? SelfReviewComments { get; private set; }

    /// <summary>When the employee handed in the self review.</summary>
    public DateTimeOffset? SelfReviewedAt { get; private set; }

    /// <summary>HR moved on without a self review.</summary>
    public bool SelfReviewSkipped { get; private set; }

    /// <summary>Manager's rating, 1 to 5.</summary>
    public int? ManagerReviewRating { get; private set; }

    /// <summary>Manager's comments.</summary>
    public string? ManagerReviewComments { get; private set; }

    /// <summary>When the manager review was written.</summary>
    public DateTimeOffset? ManagerReviewedAt { get; private set; }

    /// <summary>Who wrote the manager review, as shown then.</summary>
    public string? ManagerReviewedByName { get; private set; }

    /// <summary>Final rating, 1 to 5.</summary>
    public int? FinalRating { get; private set; }

    /// <summary>HR's note on the final rating.</summary>
    public string? FinalComments { get; private set; }

    /// <summary>When HR signed off.</summary>
    public DateTimeOffset? FinalizedAt { get; private set; }

    /// <summary>Who signed off, as shown then.</summary>
    public string? FinalizedByName { get; private set; }

    private Appraisal() { }

    /// <summary>Adds an employee to a cycle.</summary>
    public static Appraisal Create(int companyId, int cycleId, int employeeId, int? reviewerEmployeeId) => new()
    {
        CompanyId = companyId,
        CycleId = cycleId,
        EmployeeId = employeeId,
        ReviewerEmployeeId = reviewerEmployeeId == employeeId ? null : reviewerEmployeeId,
        Status = AppraisalStatus.PendingSelfReview,
        IsActive = true
    };

    /// <summary>The employee hands in their self review.</summary>
    public void SubmitSelfReview(int rating, string comments, DateTimeOffset at)
    {
        Expect(AppraisalStatus.PendingSelfReview);
        SelfReviewRating = Rating(rating);
        SelfReviewComments = Text(comments);
        SelfReviewedAt = at;
        Status = AppraisalStatus.PendingManagerReview;
    }

    /// <summary>HR moves on without the employee's self review.</summary>
    public void SkipSelfReview()
    {
        Expect(AppraisalStatus.PendingSelfReview);
        SelfReviewSkipped = true;
        Status = AppraisalStatus.PendingManagerReview;
    }

    /// <summary>The manager (or HR) writes their review.</summary>
    public void SubmitManagerReview(int rating, string comments, string byName, DateTimeOffset at)
    {
        Expect(AppraisalStatus.PendingManagerReview);
        ManagerReviewRating = Rating(rating);
        ManagerReviewComments = Text(comments);
        ManagerReviewedByName = byName;
        ManagerReviewedAt = at;
        Status = AppraisalStatus.ReadyToFinalize;
    }

    /// <summary>HR returns the manager review for another look.</summary>
    public void ReturnToManager()
    {
        Expect(AppraisalStatus.ReadyToFinalize);
        Status = AppraisalStatus.PendingManagerReview;
    }

    /// <summary>HR signs off the final rating.</summary>
    public void Finalize(int rating, string? comments, string byName, DateTimeOffset at)
    {
        Expect(AppraisalStatus.ReadyToFinalize);
        FinalRating = Rating(rating);
        FinalComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
        FinalizedByName = byName;
        FinalizedAt = at;
        Status = AppraisalStatus.Finalized;
    }

    /// <summary>Changes who writes the manager review, before it is written.</summary>
    public void ChangeReviewer(int? reviewerEmployeeId)
    {
        if (Status is not (AppraisalStatus.PendingSelfReview or AppraisalStatus.PendingManagerReview))
            throw new DomainException("The manager review is already written.");
        ReviewerEmployeeId = reviewerEmployeeId == EmployeeId ? null : reviewerEmployeeId;
    }

    /// <summary>Plain label of a status.</summary>
    public static string Label(AppraisalStatus status) => status switch
    {
        AppraisalStatus.PendingSelfReview => "waiting for the self review",
        AppraisalStatus.PendingManagerReview => "waiting for the manager review",
        AppraisalStatus.ReadyToFinalize => "waiting for HR sign-off",
        AppraisalStatus.Finalized => "final",
        _ => "a draft"
    };

    private void Expect(AppraisalStatus status)
    {
        if (Status != status) throw new DomainException($"The review is {Label(Status)}.");
    }

    private static int Rating(int rating) =>
        rating is < 1 or > 5 ? throw new DomainException("Ratings go from 1 to 5.") : rating;

    private static string Text(string comments) =>
        string.IsNullOrWhiteSpace(comments) ? throw new DomainException("Write a few words with the rating.") : comments.Trim();
}

/// <summary>Something an employee aims to achieve, with progress.</summary>
public class Goal : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company (the employee's).</summary>
    public int CompanyId { get; private set; }

    /// <summary>Whose goal.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Whose goal.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Details.</summary>
    public string? Description { get; private set; }

    /// <summary>By when.</summary>
    public DateOnly TargetDate { get; private set; }

    /// <summary>0 to 100.</summary>
    public int ProgressPercentage { get; private set; }

    /// <summary>In progress, completed or cancelled.</summary>
    public GoalStatus Status { get; private set; } = GoalStatus.InProgress;

    /// <summary>Note with the last progress update.</summary>
    public string? ProgressNote { get; private set; }

    /// <summary>When progress was last updated.</summary>
    public DateTimeOffset? ProgressUpdatedAt { get; private set; }

    /// <summary>When it reached 100%.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Who set the goal, as shown then.</summary>
    public string SetByName { get; private set; } = string.Empty;

    private Goal() { }

    /// <summary>Sets a goal.</summary>
    public static Goal Create(int companyId, int employeeId, string title, string? description, DateOnly targetDate, string setByName)
    {
        var goal = new Goal { CompanyId = companyId, EmployeeId = employeeId, SetByName = setByName, IsActive = true };
        goal.Set(title, description, targetDate);
        return goal;
    }

    /// <summary>Changes the title, details or date.</summary>
    public void Edit(string title, string? description, DateOnly targetDate)
    {
        EnsureNotCancelled();
        Set(title, description, targetDate);
    }

    /// <summary>Records progress; 100% completes the goal, less reopens it.</summary>
    public void UpdateProgress(int percentage, string? note, DateTimeOffset at)
    {
        EnsureNotCancelled();
        if (percentage is < 0 or > 100) throw new DomainException("Progress goes from 0 to 100.");
        ProgressPercentage = percentage;
        ProgressNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ProgressUpdatedAt = at;
        if (percentage == 100)
        {
            if (Status != GoalStatus.Completed) CompletedAt = at;
            Status = GoalStatus.Completed;
        }
        else
        {
            Status = GoalStatus.InProgress;
            CompletedAt = null;
        }
    }

    /// <summary>Drops the goal.</summary>
    public void Cancel()
    {
        EnsureNotCancelled();
        Status = GoalStatus.Cancelled;
    }

    private void EnsureNotCancelled()
    {
        if (Status == GoalStatus.Cancelled) throw new DomainException("The goal is cancelled.");
    }

    private void Set(string title, string? description, DateOnly targetDate)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Enter a title.");
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        TargetDate = targetDate;
    }
}
