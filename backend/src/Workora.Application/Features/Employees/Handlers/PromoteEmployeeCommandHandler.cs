using AutoMapper;
using MediatR;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="PromoteEmployeeCommand"/>.
/// </summary>
public class PromoteEmployeeCommandHandler : IRequestHandler<PromoteEmployeeCommand, ApiResponse<EmployeeDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="PromoteEmployeeCommandHandler"/> class.
    /// </summary>
    public PromoteEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDesignationRepository designationRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _employeeRepository = employeeRepository;
        _designationRepository = designationRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDto>> Handle(PromoteEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.NotFound);
        }

        if (employee.EmploymentStatus != EmploymentStatus.Active)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.OnlyActiveEmployeesCanBePromoted);
        }

        var newDesignation = await _designationRepository.GetByIdAsync(request.NewDesignationId, cancellationToken);
        if (newDesignation == null)
        {
            return ApiResponse<EmployeeDto>.Fail(DesignationMessages.NotFound);
        }

        if (newDesignation.DepartmentId != employee.DepartmentId)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.ChooseDesignationInEmployeesDepartmentOr);
        }

        if (employee.DesignationId == request.NewDesignationId)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.AlreadyAtDesignation);
        }

        employee.Transfer(
            employee.DepartmentId,
            request.NewDesignationId,
            employee.BranchId,
            employee.ManagerId,
            request.Remarks ?? $"Promoted to {newDesignation.Title}");

        _employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var fullyLoaded = await _employeeRepository.GetWithFullDetailsAsync(employee.Id, cancellationToken);
        var dto = _mapper.Map<EmployeeDto>(fullyLoaded ?? employee);
        return ApiResponse<EmployeeDto>.Success(dto, EmployeeMessages.Updated);
    }
}
