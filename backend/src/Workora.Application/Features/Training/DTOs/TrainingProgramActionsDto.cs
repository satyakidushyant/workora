namespace Workora.Application.Features.Training.DTOs;

/// <summary>What the signed-in user may do with a program.</summary>
public record TrainingProgramActionsDto(bool Edit, bool Publish, bool Complete, bool Cancel, bool Nominate, bool Enrol);
