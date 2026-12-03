using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="AssignShiftCommand"/>: the new shift replaces whatever the employee works from that day.
/// </summary>
public class AssignShiftCommandHandler : IRequestHandler<AssignShiftCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignShiftCommandHandler"/> class.
    /// </summary>
    public AssignShiftCommandHandler(
        IShiftRepository shiftRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(AssignShiftCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var shift = await _shiftRepository.GetByIdAsync(request.ShiftId, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.ShiftNotFound.GetDescription());
        }

        var problem = ShiftPlacement.CheckEligible(employee, shift, request.EffectiveFrom);
        if (problem != null)
        {
            return ApiResponse<bool>.Fail(problem);
        }

        await ShiftPlacement.PlaceAsync(_shiftRepository, employee.Id, shift.Id, request.EffectiveFrom, request.EffectiveTo, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.ShiftAssigned.GetDescription());
    }
}
