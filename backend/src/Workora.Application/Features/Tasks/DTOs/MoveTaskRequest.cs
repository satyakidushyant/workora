using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>Body of the move endpoints.</summary>
public record MoveTaskRequest(string? Comment);
