using AutoMapper;
using MediatR;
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
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateBranchCommandHandler"/> class.
    /// </summary>
    public CreateBranchCommandHandler(
        IBranchRepository branchRepository,
        ICompanyRepository companyRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _branchRepository = branchRepository;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BranchDto>> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<BranchDto>.Fail(CompanyMessages.NotFound);
        }

        var isUnique = await _branchRepository.IsCodeUniqueAsync(request.CompanyId, request.Code, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<BranchDto>.Fail(BranchMessages.CodeAlreadyExists);
        }

        var branch = Branch.Create(
            request.CompanyId,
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

        var dto = _mapper.Map<BranchDto>(branch);
        return ApiResponse<BranchDto>.Success(dto, BranchMessages.Created);
    }
}
