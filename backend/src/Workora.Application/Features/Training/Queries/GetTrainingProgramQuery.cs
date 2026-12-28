using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Queries;

/// <summary>One program with the enrolments the caller may see.</summary>
public record GetTrainingProgramQuery(Guid Id) : IRequest<ApiResponse<TrainingProgramDetailDto>>;
