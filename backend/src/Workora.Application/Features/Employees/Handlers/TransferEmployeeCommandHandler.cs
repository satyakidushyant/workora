using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="TransferEmployeeCommand"/>.
/// </summary>
public class TransferEmployeeCommandHandler : IRequestHandler<TransferEmployeeCommand, ApiResponse<EmployeeDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransferEmployeeCommandHandler"/> class.
    /// </summary>
    public TransferEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDto>> Handle(TransferEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.NotFound);
        }

        var department = await _departmentRepository.GetByUuidAsync(request.DepartmentId, cancellationToken);
        if (department == null)
        {
            return ApiResponse<EmployeeDto>.Fail(DepartmentMessages.NotFound);
        }

        var designation = await _designationRepository.GetByUuidAsync(request.DesignationId, cancellationToken);
        if (designation == null)
        {
            return ApiResponse<EmployeeDto>.Fail(DesignationMessages.NotFound);
        }

        var branch = await _branchRepository.GetByUuidAsync(request.BranchId, cancellationToken);
        if (branch == null)
        {
            return ApiResponse<EmployeeDto>.Fail(BranchMessages.NotFound);
        }

        // An employee never moves between companies (legal entities); that is an exit plus a new hire.
        if (department.CompanyId != employee.CompanyId || branch.CompanyId != employee.CompanyId)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.DepartmentAndBranchMustBelongTo);
        }

        employee.Transfer(department.Id, designation.Id, branch.Id,
            await _ids.RequireIdOrKeepHiddenAsync<Employee>(request.ManagerId, employee.ManagerId, cancellationToken), request.Notes);
        _employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await _mapper.Map<EmployeeDto>(employee).WithUuidsAsync(employee, _ids, cancellationToken);
        return ApiResponse<EmployeeDto>.Success(dto, EmployeeMessages.Transferred);
    }
}
