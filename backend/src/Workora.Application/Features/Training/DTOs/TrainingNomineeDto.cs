namespace Workora.Application.Features.Training.DTOs;

/// <summary>An employee the caller may nominate for a program.</summary>
public record TrainingNomineeDto(int EmployeeId, string Name, string EmployeeCode, string? DepartmentName, bool Enrolled);
