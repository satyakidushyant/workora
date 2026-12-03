using FluentValidation;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Runs the lifecycle rules now (normally hourly) — for operations and tests.
/// </summary>
/// <param name="Today">The date to evaluate; today (UTC) when null.</param>
public record RunTenantLifecycleCommand(DateOnly? Today = null) : IRequest<ApiResponse<TenantLifecycleResult>>;
