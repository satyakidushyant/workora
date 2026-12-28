using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>Gives seats to chosen employees and/or a whole department (HR), or to the caller's reports (managers).</summary>
public record NominateForTrainingCommand(int ProgramId, IReadOnlyList<Guid> EmployeeIds, Guid? DepartmentId) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
