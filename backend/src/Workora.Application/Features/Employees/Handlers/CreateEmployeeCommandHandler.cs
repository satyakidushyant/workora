using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="CreateEmployeeCommand"/>.
/// </summary>
public class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, ApiResponse<EmployeeDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPlanLimitService _planLimits;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateEmployeeCommandHandler"/> class.
    /// </summary>
    public CreateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPlanLimitService planLimits,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _planLimits = planLimits;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDto>> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        EmailAddress emailObj;
        try
        {
            emailObj = EmailAddress.Create(request.Email);
        }
        catch (ArgumentException ex)
        {
            return ApiResponse<EmployeeDto>.Fail(ex.Message);
        }

        var isEmailUnique = await _employeeRepository.IsEmailUniqueAsync(emailObj, null, cancellationToken);
        if (!isEmailUnique)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.EmailAlreadyExists);
        }

        var isNationalIdUnique = await _employeeRepository.IsNationalIdUniqueAsync(request.NationalId, null, cancellationToken);
        if (!isNationalIdUnique)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.NationalIdAlreadyExists);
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

        if (branch.CompanyId != department.CompanyId)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.BranchAndDepartmentMustBelongTo);
        }

        await _planLimits.EnsureSeatsAvailableAsync(1, cancellationToken);

        var year = request.HireDate.Year;
        var seq = await _employeeRepository.GetCountForCodeGenerationAsync(year, cancellationToken) + 1;
        var employeeCode = $"EMP-{year}-{seq:D4}";

        var employee = Employee.Create(
            department.CompanyId,
            employeeCode,
            request.FirstName,
            request.LastName,
            emailObj,
            request.Phone,
            request.NationalId,
            request.DateOfBirth,
            request.Gender,
            request.MaritalStatus,
            request.HireDate,
            department.Id,
            designation.Id,
            branch.Id,
            await _ids.RequireIdAsync<Employee>(request.ManagerId, cancellationToken),
            null,
            EmploymentStatus.Active,
            request.EmploymentType,
            request.Address);

        await _employeeRepository.AddAsync(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var fullyLoaded = await _employeeRepository.GetWithFullDetailsAsync(employee.Id, cancellationToken);
        var saved = fullyLoaded ?? employee;
        var dto = await _mapper.Map<EmployeeDto>(saved).WithUuidsAsync(saved, _ids, cancellationToken);
        return ApiResponse<EmployeeDto>.Success(dto, EmployeeMessages.Created);
    }
}
