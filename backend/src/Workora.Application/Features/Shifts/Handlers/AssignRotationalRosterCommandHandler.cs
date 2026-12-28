using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="AssignRotationalRosterCommand"/>: gives one shift to several employees at once.
/// Nothing is saved when any employee cannot take the shift.
/// </summary>
public class AssignRotationalRosterCommandHandler : IRequestHandler<AssignRotationalRosterCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IShiftRosterRepository _rosterRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignRotationalRosterCommandHandler"/> class.
    /// </summary>
    public AssignRotationalRosterCommandHandler(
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
    public async Task<ApiResponse<bool>> Handle(AssignRotationalRosterCommand request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetByUuidAsync(request.ShiftId, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<bool>.Fail(ShiftMessages.NotFound);
        }

        var employees = new List<Domain.Entities.Employee>();
        foreach (var id in request.EmployeeIds.Distinct())
        {
            var employee = await _employeeRepository.GetByUuidAsync(id, cancellationToken);
            if (employee == null)
            {
                return ApiResponse<bool>.Fail(EmployeeMessages.NotFound);
            }

            var problem = ShiftPlacement.CheckEligible(employee, shift, request.EffectiveFrom);
            if (problem != null)
            {
                return ApiResponse<bool>.Fail(problem);
            }

            employees.Add(employee);
        }

        foreach (var employee in employees)
        {
            await ShiftPlacement.PlaceAsync(_shiftRepository, _rosterRepository, employee.Id, shift.Id, request.EffectiveFrom, request.EffectiveTo, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ShiftMessages.RosterAssigned);
    }
}
