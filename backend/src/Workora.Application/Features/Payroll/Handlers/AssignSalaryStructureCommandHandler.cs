using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="AssignSalaryStructureCommand"/>.
/// </summary>
public class AssignSalaryStructureCommandHandler : IRequestHandler<AssignSalaryStructureCommand, ApiResponse<bool>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignSalaryStructureCommandHandler"/> class.
    /// </summary>
    public AssignSalaryStructureCommandHandler(
        ISalaryStructureRepository salaryStructureRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(AssignSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.NotFound);
        }

        var structure = await _salaryStructureRepository.GetByIdAsync(await _ids.IdOrNoMatchAsync<SalaryStructure>(request.SalaryStructureId, cancellationToken), cancellationToken);
        if (structure == null)
        {
            return ApiResponse<bool>.Fail(PayrollMessages.SalaryStructureNotFound);
        }

        if (structure.CompanyId != employee.CompanyId)
        {
            const string other = "This salary structure belongs to another company.";
            return ApiResponse<bool>.Fail(other, [new FieldError("SalaryStructureId", other)]);
        }

        if (request.EffectiveFrom < employee.HireDate)
        {
            var early = string.Format(PayrollMessages.SalaryCannotStartBeforeJoiningDateFormat, employee.HireDate);
            return ApiResponse<bool>.Fail(early, [new FieldError("EffectiveFrom", early)]);
        }

        if (employee.TerminationDate.HasValue && request.EffectiveFrom > employee.TerminationDate.Value)
        {
            const string ended = "The salary cannot start after employment has ended.";
            return ApiResponse<bool>.Fail(ended, [new FieldError("EffectiveFrom", ended)]);
        }

        if (await _salaryStructureRepository.HasAssignmentStartingFromAsync(employee.Id, request.EffectiveFrom, cancellationToken))
        {
            const string later = "A salary already starts on or after this date. Choose a later date.";
            return ApiResponse<bool>.Fail(later, [new FieldError("EffectiveFrom", later)]);
        }

        var activeAssignment = await _salaryStructureRepository.GetActiveEmployeeAssignmentAsync(employee.Id, request.EffectiveFrom, cancellationToken);
        if (activeAssignment != null)
        {
            activeAssignment.EndAssignment(request.EffectiveFrom.AddDays(-1));
        }

        var assignment = EmployeeSalaryAssignment.Create(
            employee.Id,
            structure.Id,
            request.BaseSalary,
            request.EffectiveFrom,
            request.EffectiveTo);

        await _salaryStructureRepository.AssignStructureAsync(assignment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, PayrollMessages.SalaryStructureAssigned);
    }
}
