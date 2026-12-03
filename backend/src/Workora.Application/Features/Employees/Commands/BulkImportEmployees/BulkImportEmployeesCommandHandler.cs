using Workora.Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Shared.Responses;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

using Workora.Application.Features.Employees.DTOs;
namespace Workora.Application.Features.Employees.Commands.BulkImportEmployees;

/// <summary>
/// Handler for <see cref="BulkImportEmployeesCommand"/>.
/// </summary>
public class BulkImportEmployeesCommandHandler : IRequestHandler<BulkImportEmployeesCommand, ApiResponse<int>>
{
    private readonly IGenericRepository<Employee> _employeeRepository;
    private readonly IGenericRepository<Department> _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPlanLimitService _planLimits;

    /// <summary>
    /// Initializes a new instance of the <see cref="BulkImportEmployeesCommandHandler"/> class.
    /// </summary>
    public BulkImportEmployeesCommandHandler(
        IGenericRepository<Employee> employeeRepository,
        IGenericRepository<Department> departmentRepository,
        IUnitOfWork unitOfWork,
        IPlanLimitService planLimits)
    {
        _planLimits = planLimits;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes bulk employee import.
    /// </summary>
    public async Task<ApiResponse<int>> Handle(BulkImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        // The whole batch is checked before any row is added.
        await _planLimits.EnsureSeatsAvailableAsync(request.Employees.Count, cancellationToken);

        int count = 0;
        var companyByDepartment = new Dictionary<int, int>();
        foreach (var item in request.Employees)
        {
            if (!companyByDepartment.TryGetValue(item.DepartmentId, out var companyId))
            {
                // The department lookup is tenant/company filtered, so a foreign department is simply not found.
                var department = await _departmentRepository.GetByIdAsync(item.DepartmentId, cancellationToken);
                if (department == null)
                {
                    return ApiResponse<int>.Fail(ResponseMessage.DepartmentNotFound.GetDescription());
                }

                companyId = department.CompanyId;
                companyByDepartment[item.DepartmentId] = companyId;
            }

            var emailVo = EmailAddress.Create(item.Email);
            var emp = Employee.Create(
                companyId,
                item.EmployeeCode,
                item.FirstName,
                item.LastName,
                emailVo,
                item.Phone,
                string.IsNullOrWhiteSpace(item.NationalId) ? $"NAT-{Guid.NewGuid():N}"[..12] : item.NationalId,
                item.DateOfBirth,
                item.Gender,
                MaritalStatus.Single,
                item.JoiningDate,
                item.DepartmentId,
                item.DesignationId,
                item.BranchId,
                null,
                null,
                EmploymentStatus.Active,
                item.EmploymentType);

            await _employeeRepository.AddAsync(emp, cancellationToken);
            count++;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<int>.Success(count, ResponseMessage.EmployeesBulkImported.GetDescription());
    }
}
