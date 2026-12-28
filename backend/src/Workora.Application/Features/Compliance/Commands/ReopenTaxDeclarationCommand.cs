using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands;

/// <summary>
/// HR opens a verified tax declaration again so the employee can change it.
/// </summary>
public record ReopenTaxDeclarationCommand(Guid Id) : IRequest<ApiResponse<TaxDeclarationDto>>;
