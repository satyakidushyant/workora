using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Shifts.Commands.SwapEmployeeShifts;

/// <summary>
/// Handler for <see cref="SwapEmployeeShiftsCommand"/>: from the swap date each employee works the other's shift.
/// </summary>
public class SwapEmployeeShiftsCommandHandler : IRequestHandler<SwapEmployeeShiftsCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="SwapEmployeeShiftsCommandHandler"/> class.
    /// </summary>
    public SwapEmployeeShiftsCommandHandler(IShiftRepository shiftRepository, IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SwapEmployeeShiftsCommand request, CancellationToken cancellationToken)
    {
        var a1 = await _shiftRepository.GetActiveAssignmentAsync(request.EmployeeId1, request.SwapDate, cancellationToken);
        var a2 = await _shiftRepository.GetActiveAssignmentAsync(request.EmployeeId2, request.SwapDate, cancellationToken);
        if (a1 == null || a2 == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.ShiftSwapInvalidAssignments.GetDescription());
        }

        if (a1.ShiftId == a2.ShiftId)
        {
            return ApiResponse<bool>.Fail("Both employees already work the same shift.");
        }

        Replace(a1, request.SwapDate);
        Replace(a2, request.SwapDate);
        await _shiftRepository.AssignShiftAsync(EmployeeShiftAssignment.Create(request.EmployeeId1, a2.ShiftId, request.SwapDate, a1.EffectiveTo), cancellationToken);
        await _shiftRepository.AssignShiftAsync(EmployeeShiftAssignment.Create(request.EmployeeId2, a1.ShiftId, request.SwapDate, a2.EffectiveTo), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ResponseMessage.ShiftSwapped.GetDescription());
    }

    private static void Replace(EmployeeShiftAssignment assignment, DateOnly swapDate)
    {
        if (assignment.EffectiveFrom >= swapDate)
        {
            assignment.Cancel();
        }
        else
        {
            assignment.EndAssignment(swapDate.AddDays(-1));
        }
    }
}
