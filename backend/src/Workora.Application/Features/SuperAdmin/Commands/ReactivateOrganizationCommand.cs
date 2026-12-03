using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Command to reactivate a suspended tenant organization.
/// </summary>
public record ReactivateOrganizationCommand(int Id) : IRequest<ApiResponse<bool>>;
