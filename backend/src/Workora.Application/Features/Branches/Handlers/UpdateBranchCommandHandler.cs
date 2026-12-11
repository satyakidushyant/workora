using MediatR;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Handlers;

/// <summary>
/// Handler for <see cref="UpdateBranchCommand"/>.
/// </summary>
public class UpdateBranchCommandHandler : IRequestHandler<UpdateBranchCommand, ApiResponse<BranchDto>>
{
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateBranchCommandHandler"/> class.
    /// </summary>
    public UpdateBranchCommandHandler(
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BranchDto>> Handle(UpdateBranchCommand request, CancellationToken cancellationToken)
    {
        var branch = await _branchRepository.GetDetailAsync(request.Id, cancellationToken);
        if (branch == null)
        {
            return ApiResponse<BranchDto>.Fail(BranchMessages.NotFound);
        }

        var isUnique = await _branchRepository.IsCodeUniqueAsync(branch.CompanyId, request.Code, branch.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<BranchDto>.Fail(BranchMessages.CodeAlreadyExists);
        }

        branch.Update(
            request.Name,
            request.Code,
            request.Location,
            request.Address,
            request.Timezone,
            request.IsHeadOffice,
            request.State);
        branch.SetGeofence(request.Latitude, request.Longitude, request.GeofenceRadiusMeters);

        _branchRepository.Update(branch);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<BranchDto>.Success(BranchDto.From(branch), BranchMessages.Updated);
    }
}
