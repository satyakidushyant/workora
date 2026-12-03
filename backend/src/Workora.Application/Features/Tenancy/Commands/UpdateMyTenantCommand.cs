using FluentValidation;
using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Commands;

/// <summary>
/// Updates the current organization's profile (<c>PUT /api/v1/tenant</c>, permission <c>tenant.manage</c>).
/// </summary>
/// <param name="Name">Display name.</param>
/// <param name="PrimaryEmail">Contact email.</param>
/// <param name="Phone">Phone.</param>
/// <param name="LegalName">Legal name of the group.</param>
public record UpdateMyTenantCommand(string Name, string PrimaryEmail, string? Phone, string? LegalName) : IRequest<ApiResponse<TenantProfileDto>>;
