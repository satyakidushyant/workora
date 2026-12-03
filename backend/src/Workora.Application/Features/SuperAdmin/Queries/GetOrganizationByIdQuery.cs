using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Queries;

/// <summary>
/// Query to retrieve details for a specific organization.
/// </summary>
public record GetOrganizationByIdQuery(int Id) : IRequest<ApiResponse<OrganizationDto>>;
