namespace Workora.Application.Features.Training.DTOs;

/// <summary>The caller's programs, and the open programs they can sign up for.</summary>
public record MyTrainingDto(IReadOnlyList<TrainingRecordDto> Records, IReadOnlyList<TrainingProgramDto> SignUps);
