using FluentValidation;
using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Replaces an organization's module overrides (add-ons and removals).
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="Overrides">The complete new override list.</param>
public record SetTenantModuleOverridesCommand(Guid TenantUuid, List<ModuleOverrideDto> Overrides) : IRequest<ApiResponse<TenantProfileDto>>;
