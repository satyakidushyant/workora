using AutoMapper;
using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>
/// Command to mark an employee's training program enrollment as complete.
/// </summary>
public record CompleteTrainingEnrollmentCommand(int Id) : IRequest<ApiResponse<TrainingEnrollmentDto>>;
