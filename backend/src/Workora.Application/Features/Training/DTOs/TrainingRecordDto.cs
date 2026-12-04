namespace Workora.Application.Features.Training.DTOs;

/// <summary>One program an employee is or was in, with their enrolment.</summary>
public record TrainingRecordDto(TrainingProgramDto Program, TrainingEnrollmentDto Enrollment);
