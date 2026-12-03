using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Body of the reviewer endpoint.</summary>
public record ChangeReviewerRequest(int? ReviewerEmployeeId);
