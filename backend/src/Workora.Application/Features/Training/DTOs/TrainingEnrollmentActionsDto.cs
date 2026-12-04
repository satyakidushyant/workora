namespace Workora.Application.Features.Training.DTOs;

/// <summary>What the signed-in user may do with one enrolment.</summary>
public record TrainingEnrollmentActionsDto(bool Withdraw, bool RecordOutcome, bool GiveFeedback);
