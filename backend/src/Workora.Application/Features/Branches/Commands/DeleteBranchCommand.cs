using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Commands;

/// <summary>
/// Command to delete a branch.
/// </summary>
public record DeleteBranchCommand(int Id) : IRequest<ApiResponse<bool>>;
