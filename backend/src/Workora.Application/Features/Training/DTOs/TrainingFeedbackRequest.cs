namespace Workora.Application.Features.Training.DTOs;

/// <summary>Body of an employee's feedback on a program.</summary>
public record TrainingFeedbackRequest(int Rating, string? Comment);
