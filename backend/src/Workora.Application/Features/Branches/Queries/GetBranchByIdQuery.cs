using MediatR;
using Workora.Application.Features.Branches.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Queries;

/// <summary>
/// Query to retrieve a branch by its ID.
/// </summary>
public record GetBranchByIdQuery(Guid Id) : IRequest<ApiResponse<BranchDto>>;
