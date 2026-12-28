using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="SwapEmployeeShiftsCommand"/>: from the swap date each employee works the other's shift.
/// </summary>
public class SwapEmployeeShiftsCommandHandler : IRequestHandler<SwapEmployeeShiftsCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="SwapEmployeeShiftsCommandHandler"/> class.
    /// </summary>
    public SwapEmployeeShiftsCommandHandler(IShiftRepository shiftRepository, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _shiftRepository = shiftRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SwapEmployeeShiftsCommand request, CancellationToken cancellationToken)
    {
        var first = await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId1, cancellationToken);
        var second = await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId2, cancellationToken);
        var a1 = await _shiftRepository.GetActiveAssignmentAsync(first, request.SwapDate, cancellationToken);
        var a2 = await _shiftRepository.GetActiveAssignmentAsync(second, request.SwapDate, cancellationToken);
        if (a1 == null || a2 == null)
        {
            return ApiResponse<bool>.Fail(ShiftMessages.SwapInvalidAssignments);
        }

        if (a1.ShiftId == a2.ShiftId)
        {
            return ApiResponse<bool>.Fail(ShiftMessages.BothEmployeesAlreadyWorkSameShift);
        }

        Replace(a1, request.SwapDate);
        Replace(a2, request.SwapDate);
        await _shiftRepository.AssignShiftAsync(EmployeeShiftAssignment.Create(first, a2.ShiftId, request.SwapDate, a1.EffectiveTo), cancellationToken);
        await _shiftRepository.AssignShiftAsync(EmployeeShiftAssignment.Create(second, a1.ShiftId, request.SwapDate, a2.EffectiveTo), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ShiftMessages.Swapped);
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
