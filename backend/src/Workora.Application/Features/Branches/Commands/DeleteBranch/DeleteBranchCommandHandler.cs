using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Branches.DTOs;
namespace Workora.Application.Features.Branches.Commands.DeleteBranch;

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
        var branch = await _branchRepository.GetByIdAsync(request.Id, cancellationToken);
        if (branch == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.BranchNotFound.GetDescription());
        }

        _branchRepository.Remove(branch);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.BranchDeleted.GetDescription());
    }
}
