namespace Workora.Shared.Constants.Messages;

/// <summary>
/// User-facing messages of the training module.
/// </summary>
public static class TrainingMessages
{
    // Programs
    public const string ProgramNotFound = "Training program not found.";
    public const string ProgramCreated = "Training program created.";
    public const string ProgramUpdated = "Training program updated.";
    public const string ProgramPublished = "Training program announced.";
    public const string ProgramCompleted = "Training program marked as held.";
    public const string ProgramCancelled = "Training program cancelled.";
    public const string TitleIsRequired = "Enter the program title.";
    public const string TrainerIsRequired = "Enter the trainer or institute.";
    public const string TextTooLong = "This is too long.";
    public const string ChooseCategory = "Choose a category.";
    public const string ChooseMode = "Choose how it is held.";
    public const string StartDateIsRequired = "Choose the start date.";
    public const string EndBeforeStart = "The end date cannot be before the start date.";
    public const string TooLong = "A program can run for at most a year.";
    public const string CapacityRangeFormat = "Seats must be between {0} and {1}.";
    public const string CapacityBelowEnrolledFormat = "{0} people are already enrolled; seats cannot be fewer.";
    public const string ProgramIsClosed = "This program is completed or cancelled and cannot change.";
    public const string NotStartedYet = "The program has not started yet.";
    public const string ReasonIsRequired = "Give a reason.";

    // Enrolments
    public const string EnrollmentNotFound = "Enrolment not found.";
    public const string NominatedOne = "1 person nominated.";
    public const string NominatedManyFormat = "{0} people nominated.";
    public const string NobodyToNominate = "Everyone chosen is already enrolled.";
    public const string ChooseWhoToNominate = "Choose employees or a department.";
    public const string ChooseEmployeesOfThisCompany = "Choose employees of this company who have not left.";
    public const string OnlyYourReports = "You can nominate only people who report to you.";
    public const string OneSeatLeft = "Only 1 seat is left.";
    public const string NotEnoughSeatsFormat = "Only {0} seats are left.";
    public const string ProgramIsFull = "The program is full.";
    public const string Enrolled = "You are enrolled.";
    public const string AlreadyEnrolled = "Already enrolled.";
    public const string SelfEnrolNotAllowed = "This program does not take sign-ups; ask HR or your manager.";
    public const string SignUpClosed = "Sign-up closed when the program started.";
    public const string Withdrawn = "Withdrawn from the program.";
    public const string OutcomeRecorded = "Outcome recorded.";
    public const string ScoreRange = "Score must be between 0 and 100.";
    public const string FeedbackSaved = "Thank you for the feedback.";
    public const string RatingRange = "Choose a rating from 1 to 5.";
    public const string ActionNotAllowed = "You cannot do this.";
    public const string NotLinked = "Your account is not linked to an employee in this company.";
}
