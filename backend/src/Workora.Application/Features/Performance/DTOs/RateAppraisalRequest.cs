using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Body of the rating endpoints.</summary>
public record RateAppraisalRequest(int Rating, string? Comments);
