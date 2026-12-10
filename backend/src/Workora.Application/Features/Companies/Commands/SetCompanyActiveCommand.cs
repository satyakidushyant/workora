using MediatR;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Commands;

/// <summary>
/// Deactivates or reactivates a company of the caller's organization (FR-06.6).
/// </summary>
/// <param name="CompanyUuid">The company.</param>
/// <param name="Active">True to reactivate, false to deactivate.</param>
public record SetCompanyActiveCommand(Guid CompanyUuid, bool Active) : IRequest<ApiResponse<CompanyDto>>;
