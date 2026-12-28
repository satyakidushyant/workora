using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Queries;

/// <summary>An employee's training history, for HR and their manager.</summary>
public record GetEmployeeTrainingQuery(Guid EmployeeId) : IRequest<ApiResponse<IReadOnlyList<TrainingRecordDto>>>;
