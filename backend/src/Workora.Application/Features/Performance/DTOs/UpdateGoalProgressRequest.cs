using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Body of the progress endpoint.</summary>
public record UpdateGoalProgressRequest(int Progress, string? Note);
