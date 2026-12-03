using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Body of the assign endpoint.</summary>
public record AssignAssetRequest(int EmployeeId, DateOnly AssignedDate, string? Notes);
