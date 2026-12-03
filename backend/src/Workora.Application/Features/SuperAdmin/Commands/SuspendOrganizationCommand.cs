using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Command to suspend a tenant organization.
/// </summary>
public record SuspendOrganizationCommand(int Id) : IRequest<ApiResponse<bool>>;
