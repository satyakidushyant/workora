using MediatR;
using Workora.Application.Features.Branches.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Handlers;

/// <summary>
/// Handler for <see cref="DeleteBranchCommand"/>.
/// </summary>
public class DeleteBranchCommandHandler : IRequestHandler<DeleteBranchCommand, ApiResponse<bool>>
{
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteBranchCommandHandler"/> class.
    /// </summary>
    public DeleteBranchCommandHandler(IBranchRepository branchRepository, IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteBranchCommand request, CancellationToken cancellationToken)
    {
        var branch = await _branchRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (branch == null)
        {
            return ApiResponse<bool>.Fail(BranchMessages.NotFound);
        }

        _branchRepository.Remove(branch);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, BranchMessages.Deleted);
    }
}
