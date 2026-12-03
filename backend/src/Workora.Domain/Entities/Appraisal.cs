using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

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
            throw new DomainException(PerformanceMessages.ManagerReviewIsAlreadyWritten);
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
        if (Status != status) throw new DomainException(string.Format(PerformanceMessages.ReviewIsFormat, Label(Status)));
    }

    private static int Rating(int rating) =>
        rating is < 1 or > 5 ? throw new DomainException(PerformanceMessages.RatingsGoFrom1To5) : rating;

    private static string Text(string comments) =>
        string.IsNullOrWhiteSpace(comments) ? throw new DomainException(PerformanceMessages.WriteFewWordsWithRating) : comments.Trim();
}
