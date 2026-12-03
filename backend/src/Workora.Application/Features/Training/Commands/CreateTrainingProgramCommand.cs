using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Commands;

/// <summary>
/// Command to create a new employee training program.
/// </summary>
public record CreateTrainingProgramCommand(
    int CompanyId,
    string Title,
    string Description,
    string TrainerName,
    DateOnly StartDate,
    DateOnly EndDate,
    int Capacity) : IRequest<ApiResponse<TrainingProgramDto>>;
