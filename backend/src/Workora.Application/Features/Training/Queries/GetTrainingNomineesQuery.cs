using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Queries;

/// <summary>The employees the caller may nominate for a program: anyone for HR, their own reports for a manager.</summary>
public record GetTrainingNomineesQuery(int ProgramId, string? SearchTerm) : IRequest<ApiResponse<IReadOnlyList<TrainingNomineeDto>>>;
