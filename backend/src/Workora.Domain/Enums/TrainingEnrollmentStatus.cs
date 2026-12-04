namespace Workora.Domain.Enums;

/// <summary>Where one employee stands in a training program.</summary>
public enum TrainingEnrollmentStatus
{
    /// <summary>Has a seat.</summary>
    Enrolled = 1,

    /// <summary>Attended and completed it.</summary>
    Completed = 2,

    /// <summary>Did not attend or did not complete it.</summary>
    NotCompleted = 3,

    /// <summary>Gave up the seat.</summary>
    Withdrawn = 4
}
