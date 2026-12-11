using System.Globalization;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Import;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Import;

/// <summary>A checked row of an employee import, ready to create when it has no problems.</summary>
public sealed class EmployeeImportRow
{
    public int RowNumber { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string NationalId { get; init; } = string.Empty;
    public DateOnly? DateOfBirth { get; init; }
    public Gender? Gender { get; init; }
    public MaritalStatus? MaritalStatus { get; init; }
    public DateOnly? JoiningDate { get; init; }
    public EmploymentType? EmploymentType { get; init; }
    public Branch? Branch { get; set; }
    public Department? Department { get; set; }
    public Designation? Designation { get; set; }
    public string? ManagerEmail { get; init; }
    public int? ManagerId { get; set; }
    public string? Address { get; init; }
    public string BranchText { get; init; } = string.Empty;
    public string DepartmentText { get; init; } = string.Empty;
    public string DesignationText { get; init; } = string.Empty;
    public List<FieldError> Problems { get; } = new();

    public void Problem(EmployeeImportColumn column, string message) => Problems.Add(new FieldError(column.Header, message));
}

/// <summary>The checked file: its rows, or a problem with the whole file or the plan's seats.</summary>
public sealed record EmployeeImportPlan(int CompanyId, IReadOnlyList<EmployeeImportRow> Rows, string? Problem)
{
    public int WithProblems => Rows.Count(r => r.Problems.Count > 0);

    public bool CanImport => Problem == null && Rows.Count > 0 && WithProblems == 0;
}

/// <summary>Reads and checks an employee import file for the active company, the same way adding one employee does (FR-13.5).</summary>
public sealed class EmployeeImportPlanner
{
    /// <summary>The largest file accepted.</summary>
    public const int MaxFileBytes = 2 * 1024 * 1024;

    /// <summary>The most employees imported at once.</summary>
    public const int MaxRows = 1000;

    private readonly ITenantContext _tenant;
    private readonly IEmployeeRepository _employees;
    private readonly IBranchRepository _branches;
    private readonly IDepartmentRepository _departments;
    private readonly IDesignationRepository _designations;
    private readonly IPlanLimitService _planLimits;

    public EmployeeImportPlanner(
        ITenantContext tenant,
        IEmployeeRepository employees,
        IBranchRepository branches,
        IDepartmentRepository departments,
        IDesignationRepository designations,
        IPlanLimitService planLimits)
    {
        _tenant = tenant;
        _employees = employees;
        _branches = branches;
        _departments = departments;
        _designations = designations;
        _planLimits = planLimits;
    }

    /// <summary>Checks <paramref name="file"/>; <paramref name="checkSeats"/> also asks the plan for room for the whole batch.</summary>
    public async Task<EmployeeImportPlan> PlanAsync(UploadedFile? file, bool checkSeats, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not { } companyId)
        {
            return new EmployeeImportPlan(0, [], ImportMessages.ChooseACompany);
        }

        if (file == null || file.Length == 0)
        {
            return new EmployeeImportPlan(companyId, [], ImportMessages.ChooseAFile);
        }

        if (file.Length > MaxFileBytes)
        {
            return new EmployeeImportPlan(companyId, [], string.Format(CultureInfo.InvariantCulture, ImportMessages.FileTooLargeFormat, MaxFileBytes / (1024 * 1024)));
        }

        SpreadsheetTable table;
        try
        {
            using var buffer = new MemoryStream();
            await file.Content.CopyToAsync(buffer, cancellationToken);
            table = SpreadsheetReader.Read(buffer.ToArray(), file.FileName);
        }
        catch (SpreadsheetFormatException ex)
        {
            return new EmployeeImportPlan(companyId, [], ex.Message);
        }

        var columns = EmployeeImportColumns.Locate(table.Headers);
        var missing = EmployeeImportColumns.All.Where(c => c.Required && !columns.ContainsKey(c)).Select(c => c.Header).ToList();
        if (missing.Count > 0)
        {
            return new EmployeeImportPlan(companyId, [], string.Format(CultureInfo.InvariantCulture, ImportMessages.MissingColumnsFormat, string.Join(", ", missing)));
        }

        if (table.Rows.Count == 0)
        {
            return new EmployeeImportPlan(companyId, [], ImportMessages.NoRows);
        }

        if (table.Rows.Count > MaxRows)
        {
            return new EmployeeImportPlan(companyId, [], string.Format(CultureInfo.InvariantCulture, ImportMessages.TooManyRowsFormat, table.Rows.Count, MaxRows));
        }

        var rows = table.Rows.Select(r => Parse(r, columns)).ToList();
        await ResolveAsync(rows, companyId, cancellationToken);

        string? problem = null;
        if (checkSeats && rows.All(r => r.Problems.Count == 0))
        {
            try
            {
                await _planLimits.EnsureSeatsAvailableAsync(rows.Count, cancellationToken);
            }
            catch (TenantAccessException ex)
            {
                problem = ex.Message;
            }
        }

        return new EmployeeImportPlan(companyId, rows, problem);
    }

    private static EmployeeImportRow Parse(SpreadsheetRow source, IReadOnlyDictionary<EmployeeImportColumn, int> columns)
    {
        string Cell(EmployeeImportColumn column) => columns.TryGetValue(column, out var index) ? source[index] : string.Empty;
        string? Optional(EmployeeImportColumn column) => string.IsNullOrWhiteSpace(Cell(column)) ? null : Cell(column);

        var row = new EmployeeImportRow
        {
            RowNumber = source.RowNumber,
            FirstName = Cell(EmployeeImportColumns.FirstName),
            LastName = Cell(EmployeeImportColumns.LastName),
            Email = Cell(EmployeeImportColumns.Email).ToLowerInvariant(),
            Phone = Optional(EmployeeImportColumns.Phone),
            NationalId = Cell(EmployeeImportColumns.NationalId).ToUpperInvariant(),
            DateOfBirth = EmployeeImportColumns.ParseDate(Cell(EmployeeImportColumns.DateOfBirth)),
            Gender = EmployeeImportColumns.ParseGender(Cell(EmployeeImportColumns.Gender)),
            MaritalStatus = EmployeeImportColumns.ParseMaritalStatus(Cell(EmployeeImportColumns.MaritalStatus)),
            JoiningDate = EmployeeImportColumns.ParseDate(Cell(EmployeeImportColumns.JoiningDate)),
            EmploymentType = EmployeeImportColumns.ParseEmploymentType(Cell(EmployeeImportColumns.EmploymentType)),
            Address = Optional(EmployeeImportColumns.Address),
            ManagerEmail = Optional(EmployeeImportColumns.ManagerEmail)?.ToLowerInvariant(),
            BranchText = Cell(EmployeeImportColumns.Branch),
            DepartmentText = Cell(EmployeeImportColumns.Department),
            DesignationText = Cell(EmployeeImportColumns.Designation),
        };

        Text(row, EmployeeImportColumns.FirstName, row.FirstName, 100, true);
        Text(row, EmployeeImportColumns.LastName, row.LastName, 100, true);
        Text(row, EmployeeImportColumns.Phone, row.Phone, 20, false);
        Text(row, EmployeeImportColumns.NationalId, row.NationalId, 50, true);
        Text(row, EmployeeImportColumns.Address, row.Address, 500, false);

        if (string.IsNullOrEmpty(row.Email))
        {
            row.Problem(EmployeeImportColumns.Email, ImportMessages.Required);
        }
        else
        {
            try
            {
                EmailAddress.Create(row.Email);
            }
            catch (ArgumentException ex)
            {
                row.Problem(EmployeeImportColumns.Email, ex.Message);
            }
        }

        Date(row, EmployeeImportColumns.DateOfBirth, row.DateOfBirth, Cell(EmployeeImportColumns.DateOfBirth));
        Date(row, EmployeeImportColumns.JoiningDate, row.JoiningDate, Cell(EmployeeImportColumns.JoiningDate));
        if (row.DateOfBirth is { } dob && row.JoiningDate is { } joined && dob > joined.AddYears(-18))
        {
            row.Problem(EmployeeImportColumns.DateOfBirth, EmployeeMessages.EmployeeMustBeAtLeast18);
        }

        Choice(row, EmployeeImportColumns.Gender, row.Gender, Cell(EmployeeImportColumns.Gender), "Male, Female, Other, Prefer not to say", true);
        Choice(row, EmployeeImportColumns.MaritalStatus, row.MaritalStatus, Cell(EmployeeImportColumns.MaritalStatus), "Single, Married, Divorced, Widowed", false);
        Choice(row, EmployeeImportColumns.EmploymentType, row.EmploymentType, Cell(EmployeeImportColumns.EmploymentType), "Full-time, Part-time, Contract, Intern", true);

        if (string.IsNullOrEmpty(row.BranchText))
        {
            row.Problem(EmployeeImportColumns.Branch, ImportMessages.Required);
        }

        if (string.IsNullOrEmpty(row.DepartmentText))
        {
            row.Problem(EmployeeImportColumns.Department, ImportMessages.Required);
        }

        if (string.IsNullOrEmpty(row.DesignationText))
        {
            row.Problem(EmployeeImportColumns.Designation, ImportMessages.Required);
        }

        return row;
    }

    private async Task ResolveAsync(List<EmployeeImportRow> rows, int companyId, CancellationToken cancellationToken)
    {
        var branches = (await _branches.GetByCompanyIdAsync(companyId, cancellationToken)).Where(b => b.IsActive).ToList();
        var departments = (await _departments.GetByCompanyIdAsync(companyId, cancellationToken)).Where(d => d.IsActive).ToList();
        var designations = new Dictionary<int, IReadOnlyList<Designation>>();
        foreach (var department in departments)
        {
            designations[department.Id] = (await _designations.GetByDepartmentIdAsync(department.Id, cancellationToken)).Where(d => d.IsActive).ToList();
        }

        static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (row.BranchText.Length > 0)
            {
                row.Branch = branches.FirstOrDefault(b => Same(b.Code, row.BranchText)) ?? branches.FirstOrDefault(b => Same(b.Name, row.BranchText));
                if (row.Branch == null)
                {
                    row.Problem(EmployeeImportColumns.Branch, ImportMessages.BranchNotFound);
                }
            }

            if (row.DepartmentText.Length > 0)
            {
                row.Department = departments.FirstOrDefault(d => Same(d.Code, row.DepartmentText)) ?? departments.FirstOrDefault(d => Same(d.Name, row.DepartmentText));
                if (row.Department == null)
                {
                    row.Problem(EmployeeImportColumns.Department, ImportMessages.DepartmentNotFound);
                }
            }

            if (row.Department != null && row.DesignationText.Length > 0)
            {
                row.Designation = designations[row.Department.Id].FirstOrDefault(d => Same(d.Title, row.DesignationText));
                if (row.Designation == null)
                {
                    row.Problem(EmployeeImportColumns.Designation, ImportMessages.DesignationNotFound);
                }
            }
        }

        // Duplicates inside the file.
        Duplicates(rows, r => r.Email, EmployeeImportColumns.Email);
        Duplicates(rows, r => r.NationalId, EmployeeImportColumns.NationalId);

        // Duplicates already in Workora, and managers, in two queries.
        var emails = rows.Select(r => r.Email).Where(e => e.Length > 0).ToList();
        var managers = rows.Select(r => r.ManagerEmail).OfType<string>();
        var known = await _employees.FindByEmailsAsync(emails.Concat(managers).Distinct().ToList(), cancellationToken);
        var takenIds = await _employees.GetTakenNationalIdsAsync(rows.Select(r => r.NationalId).Where(n => n.Length > 0).Distinct().ToList(), cancellationToken);
        var byEmail = known.GroupBy(e => e.Email.Value.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First());

        foreach (var row in rows)
        {
            if (row.Email.Length > 0 && byEmail.ContainsKey(row.Email))
            {
                row.Problem(EmployeeImportColumns.Email, EmployeeMessages.EmailAlreadyExists);
            }

            if (row.NationalId.Length > 0 && takenIds.Contains(row.NationalId))
            {
                row.Problem(EmployeeImportColumns.NationalId, EmployeeMessages.NationalIdAlreadyExists);
            }

            if (row.ManagerEmail is { } manager)
            {
                if (byEmail.TryGetValue(manager, out var found) && found.CompanyId == companyId)
                {
                    row.ManagerId = found.Id;
                }
                else
                {
                    row.Problem(EmployeeImportColumns.ManagerEmail, ImportMessages.ManagerNotFound);
                }
            }
        }
    }

    private static void Duplicates(List<EmployeeImportRow> rows, Func<EmployeeImportRow, string> value, EmployeeImportColumn column)
    {
        var first = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var v = value(row);
            if (v.Length == 0)
            {
                continue;
            }

            if (first.TryGetValue(v, out var earlier))
            {
                row.Problem(column, string.Format(CultureInfo.InvariantCulture, ImportMessages.AlsoOnRowFormat, earlier));
            }
            else
            {
                first[v] = row.RowNumber;
            }
        }
    }

    private static void Text(EmployeeImportRow row, EmployeeImportColumn column, string? value, int max, bool required)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (required)
            {
                row.Problem(column, ImportMessages.Required);
            }
        }
        else if (value.Length > max)
        {
            row.Problem(column, string.Format(CultureInfo.InvariantCulture, ImportMessages.TooLongFormat, max));
        }
    }

    private static void Date(EmployeeImportRow row, EmployeeImportColumn column, DateOnly? value, string text)
    {
        if (value == null)
        {
            row.Problem(column, string.IsNullOrWhiteSpace(text) ? ImportMessages.Required : ImportMessages.NotADate);
        }
    }

    private static void Choice<T>(EmployeeImportRow row, EmployeeImportColumn column, T? value, string text, string choices, bool required) where T : struct
    {
        if (value == null)
        {
            row.Problem(column, required && string.IsNullOrWhiteSpace(text)
                ? ImportMessages.Required
                : string.Format(CultureInfo.InvariantCulture, ImportMessages.UseOneOfFormat, choices));
        }
    }
}
