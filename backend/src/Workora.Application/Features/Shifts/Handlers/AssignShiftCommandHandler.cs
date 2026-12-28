using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="AssignShiftCommand"/>: the new shift replaces whatever the employee works from that day.
/// </summary>
public class AssignShiftCommandHandler : IRequestHandler<AssignShiftCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IShiftRosterRepository _rosterRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignShiftCommandHandler"/> class.
    /// </summary>
    public AssignShiftCommandHandler(
        IShiftRepository shiftRepository,
        IShiftRosterRepository rosterRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _rosterRepository = rosterRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(AssignShiftCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.NotFound);
        }

        var shift = await _shiftRepository.GetByUuidAsync(request.ShiftId, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<bool>.Fail(ShiftMessages.NotFound);
        }

        var problem = ShiftPlacement.CheckEligible(employee, shift, request.EffectiveFrom);
        if (problem != null)
        {
            return ApiResponse<bool>.Fail(problem);
        }

        await ShiftPlacement.PlaceAsync(_shiftRepository, _rosterRepository, employee.Id, shift.Id, request.EffectiveFrom, request.EffectiveTo, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ShiftMessages.Assigned);
    }
}
