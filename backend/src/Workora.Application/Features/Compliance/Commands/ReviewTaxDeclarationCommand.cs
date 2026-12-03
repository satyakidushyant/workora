using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands;

/// <summary>
/// HR verifies a declaration or sends it back to the employee.
/// </summary>
public record ReviewTaxDeclarationCommand(int Id, bool Accept, string? Comments) : IRequest<ApiResponse<TaxDeclarationDto>>;
