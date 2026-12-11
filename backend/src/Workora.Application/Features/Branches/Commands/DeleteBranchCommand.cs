using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Commands;

/// <summary>
/// Command to delete a branch.
/// </summary>
public record DeleteBranchCommand(Guid Id) : IRequest<ApiResponse<bool>>;
