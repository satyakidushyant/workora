using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Commands;

/// <summary>
/// Command to delete a designation.
/// </summary>
public record DeleteDesignationCommand(int Id) : IRequest<ApiResponse<bool>>;
