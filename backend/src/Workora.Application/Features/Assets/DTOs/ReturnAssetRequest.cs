using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Body of the return endpoint.</summary>
public record ReturnAssetRequest(DateOnly ReturnedDate, string? Condition, bool NeedsRepair);
