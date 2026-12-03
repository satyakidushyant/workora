using FluentValidation;
using MediatR;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Payroll.DTOs;
namespace Workora.Application.Features.Payroll.Commands.AssignSalaryStructure;

/// <summary>
/// Handler for <see cref="AssignSalaryStructureCommand"/>.
/// </summary>
public class AssignSalaryStructureCommandHandler : IRequestHandler<AssignSalaryStructureCommand, ApiResponse<bool>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignSalaryStructureCommandHandler"/> class.
    /// </summary>
    public AssignSalaryStructureCommandHandler(
        ISalaryStructureRepository salaryStructureRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork)
    {
        _salaryStructureRepository = salaryStructureRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(AssignSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var structure = await _salaryStructureRepository.GetByIdAsync(request.SalaryStructureId, cancellationToken);
        if (structure == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.SalaryStructureNotFound.GetDescription());
        }

        if (structure.CompanyId != employee.CompanyId)
        {
            const string other = "This salary structure belongs to another company.";
            return ApiResponse<bool>.Fail(other, [new FieldError("SalaryStructureId", other)]);
        }

        if (request.EffectiveFrom < employee.HireDate)
        {
            var early = $"The salary cannot start before the joining date ({employee.HireDate:dd MMM yyyy}).";
            return ApiResponse<bool>.Fail(early, [new FieldError("EffectiveFrom", early)]);
        }

        if (employee.TerminationDate.HasValue && request.EffectiveFrom > employee.TerminationDate.Value)
        {
            const string ended = "The salary cannot start after employment has ended.";
            return ApiResponse<bool>.Fail(ended, [new FieldError("EffectiveFrom", ended)]);
        }

        if (await _salaryStructureRepository.HasAssignmentStartingFromAsync(request.EmployeeId, request.EffectiveFrom, cancellationToken))
        {
            const string later = "A salary already starts on or after this date. Choose a later date.";
            return ApiResponse<bool>.Fail(later, [new FieldError("EffectiveFrom", later)]);
        }

        var activeAssignment = await _salaryStructureRepository.GetActiveEmployeeAssignmentAsync(request.EmployeeId, request.EffectiveFrom, cancellationToken);
        if (activeAssignment != null)
        {
            activeAssignment.EndAssignment(request.EffectiveFrom.AddDays(-1));
        }

        var assignment = EmployeeSalaryAssignment.Create(
            request.EmployeeId,
            request.SalaryStructureId,
            request.BaseSalary,
            request.EffectiveFrom,
            request.EffectiveTo);

        await _salaryStructureRepository.AssignStructureAsync(assignment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.SalaryStructureAssigned.GetDescription());
    }
}
