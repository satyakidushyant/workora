using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Handlers;

/// <summary>
/// Handler for <see cref="CreateBranchCommand"/>.
/// </summary>
public class CreateBranchCommandHandler : IRequestHandler<CreateBranchCommand, ApiResponse<BranchDto>>
{
    private readonly IBranchRepository _branchRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateBranchCommandHandler"/> class.
    /// </summary>
    public CreateBranchCommandHandler(
        IBranchRepository branchRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BranchDto>> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        var companyId = await _ids.RequireIdAsync<Company>(request.CompanyId, cancellationToken);

        var isUnique = await _branchRepository.IsCodeUniqueAsync(companyId, request.Code, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<BranchDto>.Fail(BranchMessages.CodeAlreadyExists);
        }

        var branch = Branch.Create(
            companyId,
            request.Name,
            request.Code,
            request.Location,
            request.Address,
            request.Timezone,
            request.IsHeadOffice,
            request.State);
        branch.SetGeofence(request.Latitude, request.Longitude, request.GeofenceRadiusMeters);

        await _branchRepository.AddAsync(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _branchRepository.GetDetailAsync(branch.Uuid, cancellationToken);
        return ApiResponse<BranchDto>.Success(BranchDto.From(saved!), BranchMessages.Created);
    }
}
