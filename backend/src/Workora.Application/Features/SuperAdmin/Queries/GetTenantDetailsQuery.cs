using FluentValidation;
using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Queries;

/// <summary>
/// Gets an organization's profile, subscription, usage and modules (platform).
/// </summary>
/// <param name="TenantUuid">The organization (tenant) uuid.</param>
public record GetTenantDetailsQuery(Guid TenantUuid) : IRequest<ApiResponse<TenantProfileDto>>;
