using MediatR;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="TerminateEmployeeCommand"/>.
/// </summary>
public class TerminateEmployeeCommandHandler : IRequestHandler<TerminateEmployeeCommand, ApiResponse<bool>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="TerminateEmployeeCommandHandler"/> class.
    /// </summary>
    public TerminateEmployeeCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(TerminateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.NotFound);
        }

        if (employee.EmploymentStatus is Domain.Enums.EmploymentStatus.Terminated or Domain.Enums.EmploymentStatus.Resigned)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.ThisEmployeeHasAlreadyLeftCompany);
        }

        if (request.TerminationDate < employee.HireDate)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.LastWorkingDayCannotBeBefore);
        }

        employee.Terminate(request.TerminationDate, request.Reason);
        _employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, EmployeeMessages.Terminated);
    }
}
