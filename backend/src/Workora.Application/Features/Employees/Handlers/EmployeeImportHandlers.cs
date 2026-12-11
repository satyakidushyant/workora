using System.Globalization;
using MediatR;
using Workora.Application.Common.Export;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Import;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>Checks an employee import file and says what importing it would do, without saving anything.</summary>
public sealed class PreviewEmployeeImportCommandHandler : IRequestHandler<PreviewEmployeeImportCommand, ApiResponse<EmployeeImportPreviewDto>>
{
    private readonly EmployeeImportPlanner _planner;

    public PreviewEmployeeImportCommandHandler(EmployeeImportPlanner planner)
    {
        _planner = planner;
    }

    public async Task<ApiResponse<EmployeeImportPreviewDto>> Handle(PreviewEmployeeImportCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planner.PlanAsync(request.File, checkSeats: true, cancellationToken);
        return ApiResponse<EmployeeImportPreviewDto>.Success(ToDto(plan));
    }

    public static EmployeeImportPreviewDto ToDto(EmployeeImportPlan plan) => new(
        plan.Rows.Count,
        plan.Rows.Count - plan.WithProblems,
        plan.WithProblems,
        plan.CanImport,
        plan.Problem,
        plan.Rows.Select(r => new EmployeeImportRowDto(
            r.RowNumber,
            $"{r.FirstName} {r.LastName}".Trim(),
            r.Email,
            r.Branch?.Name ?? NullIfEmpty(r.BranchText),
            r.Department?.Name ?? NullIfEmpty(r.DepartmentText),
            r.Designation?.Title ?? NullIfEmpty(r.DesignationText),
            r.JoiningDate,
            r.Problems)).ToList());

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}

/// <summary>Adds every employee in the file, or none when any row has a problem; the plan's seats are checked for the whole batch.</summary>
public sealed class ImportEmployeesCommandHandler : IRequestHandler<ImportEmployeesCommand, ApiResponse<EmployeeImportResultDto>>
{
    /// <summary>The most row problems listed in a refusal; the preview shows them all.</summary>
    private const int MaxListedProblems = 50;

    private readonly EmployeeImportPlanner _planner;
    private readonly IEmployeeRepository _employees;
    private readonly IPlanLimitService _planLimits;
    private readonly IUnitOfWork _unitOfWork;

    public ImportEmployeesCommandHandler(EmployeeImportPlanner planner, IEmployeeRepository employees, IPlanLimitService planLimits, IUnitOfWork unitOfWork)
    {
        _planner = planner;
        _employees = employees;
        _planLimits = planLimits;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiResponse<EmployeeImportResultDto>> Handle(ImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planner.PlanAsync(request.File, checkSeats: false, cancellationToken);
        if (plan.Problem != null)
        {
            return ApiResponse<EmployeeImportResultDto>.Fail(plan.Problem);
        }

        if (!plan.CanImport)
        {
            var problems = plan.Rows
                .SelectMany(r => r.Problems.Select(p => new FieldError($"Row {r.RowNumber}: {p.Field}", p.Message)))
                .Take(MaxListedProblems)
                .ToList();
            return ApiResponse<EmployeeImportResultDto>.Fail(
                string.Format(CultureInfo.InvariantCulture, ImportMessages.RowsHaveProblemsFormat, plan.WithProblems, plan.Rows.Count), problems);
        }

        // The whole batch is checked before any row is added (FR-02.6); this throws 422 when the plan is full.
        await _planLimits.EnsureSeatsAvailableAsync(plan.Rows.Count, cancellationToken);

        // Codes are made the same way as adding one employee.
        var sequence = await _employees.GetCountForCodeGenerationAsync(DateTime.UtcNow.Year, cancellationToken);
        foreach (var row in plan.Rows)
        {
            sequence++;
            var joined = row.JoiningDate!.Value;
            var employee = Employee.Create(
                plan.CompanyId,
                $"EMP-{joined.Year}-{sequence:D4}",
                row.FirstName,
                row.LastName,
                EmailAddress.Create(row.Email),
                row.Phone,
                row.NationalId,
                row.DateOfBirth!.Value,
                row.Gender!.Value,
                row.MaritalStatus ?? MaritalStatus.Single,
                joined,
                row.Department!.Id,
                row.Designation!.Id,
                row.Branch!.Id,
                row.ManagerId,
                null,
                EmploymentStatus.Active,
                row.EmploymentType!.Value,
                row.Address);
            await _employees.AddAsync(employee, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<EmployeeImportResultDto>.Success(
            new EmployeeImportResultDto(plan.Rows.Count),
            string.Format(CultureInfo.InvariantCulture, ImportMessages.ImportedFormat, plan.Rows.Count));
    }
}

/// <summary>Builds the import template: an empty Employees sheet, the instructions, and the company's branches, departments and designations.</summary>
public sealed class GetEmployeeImportTemplateQueryHandler : IRequestHandler<GetEmployeeImportTemplateQuery, ApiResponse<EmployeeImportTemplateFile>>
{
    private readonly ITenantContext _tenant;
    private readonly IBranchRepository _branches;
    private readonly IDepartmentRepository _departments;
    private readonly IDesignationRepository _designations;

    public GetEmployeeImportTemplateQueryHandler(ITenantContext tenant, IBranchRepository branches, IDepartmentRepository departments, IDesignationRepository designations)
    {
        _tenant = tenant;
        _branches = branches;
        _departments = departments;
        _designations = designations;
    }

    public async Task<ApiResponse<EmployeeImportTemplateFile>> Handle(GetEmployeeImportTemplateQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not { } companyId)
        {
            return ApiResponse<EmployeeImportTemplateFile>.Fail(ImportMessages.ChooseACompany);
        }

        var columns = EmployeeImportColumns.All;
        var branches = (await _branches.GetByCompanyIdAsync(companyId, cancellationToken)).Where(b => b.IsActive).OrderBy(b => b.Name).ToList();
        var departments = (await _departments.GetByCompanyIdAsync(companyId, cancellationToken)).Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
        var designationRows = new List<IReadOnlyList<object?>>();
        foreach (var department in departments)
        {
            var titles = (await _designations.GetByDepartmentIdAsync(department.Id, cancellationToken)).Where(d => d.IsActive).OrderBy(d => d.Title).ToList();
            if (titles.Count == 0)
            {
                designationRows.Add([department.Name, department.Code, null]);
            }

            designationRows.AddRange(titles.Select(t => (IReadOnlyList<object?>)[department.Name, department.Code, t.Title]));
        }

        var sheets = new List<XlsxSheet>
        {
            new("Employees", columns.Select(c => c.Header).ToList(), []),
            new("Instructions", ["Column", "Required", "What to enter", "Example"],
                columns.Select(c => (IReadOnlyList<object?>)[c.Header, c.Required ? "Yes" : "No", c.Help, c.Example]).ToList()),
            new("Branches", ["Branch", "Code"], branches.Select(b => (IReadOnlyList<object?>)[b.Name, b.Code]).ToList()),
            new("Departments", ["Department", "Code", "Designation"], designationRows),
        };

        var file = new EmployeeImportTemplateFile(XlsxWriter.Write(sheets), "employee-import-template.xlsx", XlsxWriter.ContentType);
        return ApiResponse<EmployeeImportTemplateFile>.Success(file);
    }
}
