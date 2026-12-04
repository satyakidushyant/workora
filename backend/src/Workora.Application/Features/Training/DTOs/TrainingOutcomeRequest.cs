namespace Workora.Application.Features.Training.DTOs;

/// <summary>Body of recording whether an employee completed a program.</summary>
public record TrainingOutcomeRequest(bool Completed, int? Score);
