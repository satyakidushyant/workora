using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// Body of the verify and reject endpoints.
/// </summary>
public record ReviewTaxDeclarationRequest(string? Comments);
