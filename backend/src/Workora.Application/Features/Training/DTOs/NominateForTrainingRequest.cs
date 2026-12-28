namespace Workora.Application.Features.Training.DTOs;

/// <summary>Body of nominating employees: chosen employees, a whole department, or both.</summary>
public record NominateForTrainingRequest(IReadOnlyList<Guid>? EmployeeIds, Guid? DepartmentId);
