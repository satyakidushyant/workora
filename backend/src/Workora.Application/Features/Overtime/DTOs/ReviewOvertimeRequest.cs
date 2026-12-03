using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Overtime.DTOs;

/// <summary>Body of the approve and reject endpoints.</summary>
public record ReviewOvertimeRequest(string? Comments);
