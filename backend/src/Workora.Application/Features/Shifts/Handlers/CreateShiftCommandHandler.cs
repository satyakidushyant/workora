using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="CreateShiftCommand"/>.
/// </summary>
public class CreateShiftCommandHandler : IRequestHandler<CreateShiftCommand, ApiResponse<ShiftDto>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateShiftCommandHandler"/> class.
    /// </summary>
    public CreateShiftCommandHandler(
        IShiftRepository shiftRepository,
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        IEntityIdResolver ids)
    {
        _shiftRepository = shiftRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftDto>> Handle(CreateShiftCommand request, CancellationToken cancellationToken)
    {
        var companyId = await _ids.RequireIdAsync<Company>(request.CompanyId, cancellationToken);
        int? branchId = null;

        if (request.BranchId.HasValue)
        {
            var branch = await _branchRepository.GetByUuidAsync(request.BranchId.Value, cancellationToken);
            if (branch == null || branch.CompanyId != companyId)
            {
                return ApiResponse<ShiftDto>.Fail(ShiftMessages.ChooseBranchOfThisCompany);
            }

            branchId = branch.Id;
        }

        var isUnique = await _shiftRepository.IsCodeUniqueAsync(companyId, request.Code, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<ShiftDto>.Fail(ShiftMessages.CodeAlreadyExists);
        }

        var shift = Shift.Create(
            companyId,
            request.Name,
            request.Code,
            request.StartTime,
            request.EndTime,
            request.SpansMidnight,
            request.GracePeriodMinutes,
            request.BreakMinutes,
            branchId,
            request.Description,
            request.HalfDayHours,
            request.FullDayHours);

        await _shiftRepository.AddAsync(shift, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<ShiftDto>.Success(ShiftDto.From(shift, request.CompanyId, request.BranchId), ShiftMessages.Created);
    }
}
