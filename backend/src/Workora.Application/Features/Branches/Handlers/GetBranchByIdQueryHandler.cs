using MediatR;
using Workora.Application.Features.Branches.DTOs;
using Workora.Application.Features.Branches.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Handlers;

/// <summary>
/// Handler for <see cref="GetBranchByIdQuery"/>.
/// </summary>
public class GetBranchByIdQueryHandler : IRequestHandler<GetBranchByIdQuery, ApiResponse<BranchDto>>
{
    private readonly IBranchRepository _branchRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetBranchByIdQueryHandler"/> class.
    /// </summary>
    public GetBranchByIdQueryHandler(IBranchRepository branchRepository)
    {
        _branchRepository = branchRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BranchDto>> Handle(GetBranchByIdQuery request, CancellationToken cancellationToken)
    {
        var branch = await _branchRepository.GetDetailAsync(request.Id, cancellationToken);
        if (branch == null)
        {
            return ApiResponse<BranchDto>.Fail(BranchMessages.NotFound);
        }

        return ApiResponse<BranchDto>.Success(BranchDto.From(branch));
    }
}
