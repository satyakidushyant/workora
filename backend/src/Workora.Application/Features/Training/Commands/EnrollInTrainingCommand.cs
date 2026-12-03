using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>
/// Command to enroll an employee in a training program.
/// </summary>
public record EnrollInTrainingCommand(
    int TrainingProgramId,
    int EmployeeId) : IRequest<ApiResponse<TrainingEnrollmentDto>>;
