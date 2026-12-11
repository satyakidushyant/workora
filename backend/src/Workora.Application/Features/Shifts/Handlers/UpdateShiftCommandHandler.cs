using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="UpdateShiftCommand"/>.
/// </summary>
public class UpdateShiftCommandHandler : IRequestHandler<UpdateShiftCommand, ApiResponse<ShiftDto>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateShiftCommandHandler"/> class.
    /// </summary>
    public UpdateShiftCommandHandler(
        IShiftRepository shiftRepository,
        IBranchRepository branchRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _branchRepository = branchRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftDto>> Handle(UpdateShiftCommand request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<ShiftDto>.Fail(ShiftMessages.NotFound);
        }

        int? branchId = null;
        if (request.BranchId.HasValue)
        {
            var branch = await _branchRepository.GetByUuidAsync(request.BranchId.Value, cancellationToken);
            if (branch == null || branch.CompanyId != shift.CompanyId)
            {
                return ApiResponse<ShiftDto>.Fail(ShiftMessages.ChooseBranchOfThisCompany);
            }

            branchId = branch.Id;
        }

        var isUnique = await _shiftRepository.IsCodeUniqueAsync(shift.CompanyId, request.Code, shift.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<ShiftDto>.Fail(ShiftMessages.CodeAlreadyExists);
        }

        shift.Update(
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

        _shiftRepository.Update(shift);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var companies = await _ids.FindUuidsAsync<Company>([shift.CompanyId], cancellationToken);
        return ApiResponse<ShiftDto>.Success(ShiftDto.From(shift, companies[shift.CompanyId], request.BranchId), ShiftMessages.Updated);
    }
}
