using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="BulkImportEmployeesCommand"/>.
/// </summary>
public class BulkImportEmployeesCommandHandler : IRequestHandler<BulkImportEmployeesCommand, ApiResponse<int>>
{
    private readonly IGenericRepository<Employee> _employeeRepository;
    private readonly IGenericRepository<Department> _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPlanLimitService _planLimits;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="BulkImportEmployeesCommandHandler"/> class.
    /// </summary>
    public BulkImportEmployeesCommandHandler(
        IGenericRepository<Employee> employeeRepository,
        IGenericRepository<Department> departmentRepository,
        IUnitOfWork unitOfWork,
        IPlanLimitService planLimits,
        IEntityIdResolver ids)
    {
        _ids = ids;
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

        // The uuids are looked up in one query per kind; the lookups are tenant/company filtered, so a foreign one is simply not found.
        var departmentIds = await _ids.FindIdsAsync<Department>(request.Employees.Select(e => e.DepartmentId), cancellationToken);
        var designationIds = await _ids.FindIdsAsync<Designation>(request.Employees.Select(e => e.DesignationId), cancellationToken);
        var branchIds = await _ids.FindIdsAsync<Branch>(request.Employees.Select(e => e.BranchId), cancellationToken);

        int count = 0;
        var companyByDepartment = new Dictionary<int, int>();
        foreach (var item in request.Employees)
        {
            if (!departmentIds.TryGetValue(item.DepartmentId, out var departmentId))
            {
                return ApiResponse<int>.Fail(DepartmentMessages.NotFound);
            }

            if (!designationIds.TryGetValue(item.DesignationId, out var designationId))
            {
                return ApiResponse<int>.Fail(ReferenceMessages.DesignationNotFound);
            }

            if (!branchIds.TryGetValue(item.BranchId, out var branchId))
            {
                return ApiResponse<int>.Fail(ReferenceMessages.BranchNotFound);
            }

            if (!companyByDepartment.TryGetValue(departmentId, out var companyId))
            {
                var department = await _departmentRepository.GetByIdAsync(departmentId, cancellationToken);
                if (department == null)
                {
                    return ApiResponse<int>.Fail(DepartmentMessages.NotFound);
                }

                companyId = department.CompanyId;
                companyByDepartment[departmentId] = companyId;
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
                departmentId,
                designationId,
                branchId,
                null,
                null,
                EmploymentStatus.Active,
                item.EmploymentType);

            await _employeeRepository.AddAsync(emp, cancellationToken);
            count++;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<int>.Success(count, EmployeeMessages.EmployeesBulkImported);
    }
}
