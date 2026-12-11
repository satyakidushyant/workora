using System.Text;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Handlers;
using Workora.Application.Features.Employees.Import;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Employees;

/// <summary>Importing employees from a spreadsheet (FR-13.5, FR-02.6).</summary>
public class EmployeeImportTests
{
    private const int Company = 4;
    private const string Header = "First name,Last name,Email,Phone,National ID (PAN),Date of birth,Gender,Marital status,Joining date,Employment type,Branch,Department,Designation,Manager email";

    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Mock<IDepartmentRepository> _departments = new();
    private readonly Mock<IDesignationRepository> _designations = new();
    private readonly Mock<IPlanLimitService> _planLimits = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<Employee> _added = new();

    public EmployeeImportTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        var branch = With(Branch.Create(Company, "Head Office", "HQ", "Pune"), 11);
        var department = With(Department.Create(Company, "ENG", "Engineering"), 21);
        var designation = With(Designation.Create(21, "Engineer"), 31);
        _branches.Setup(r => r.GetByCompanyIdAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync([branch]);
        _departments.Setup(r => r.GetByCompanyIdAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync([department]);
        _designations.Setup(r => r.GetByDepartmentIdAsync(21, It.IsAny<CancellationToken>())).ReturnsAsync([designation]);
        _employees.Setup(r => r.FindByEmailsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _employees.Setup(r => r.GetTakenNationalIdsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<string>());
        _employees.Setup(r => r.GetCountForCodeGenerationAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(7);
        _employees.Setup(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
            .Callback<Employee, CancellationToken>((e, _) => _added.Add(e)).ReturnsAsync((Employee e, CancellationToken _) => e);
    }

    private static string Row(string first = "Asha", string email = "asha@example.test", string pan = "ABCDE1234F", string dob = "1995-04-01",
        string gender = "Female", string joined = "01/04/2026", string type = "Full-time", string branch = "hq", string department = "Engineering",
        string designation = "engineer", string manager = "") =>
        $"{first},Rao,{email},9820012345,{pan},{dob},{gender},,{joined},{type},{branch},{department},{designation},{manager}";

    private static UploadedFile Csv(params string[] rows)
    {
        var bytes = Encoding.UTF8.GetBytes(string.Join("\n", rows.Prepend(Header)));
        return new UploadedFile(new MemoryStream(bytes), "employees.csv", "text/csv", bytes.Length);
    }

    private EmployeeImportPlanner Planner() =>
        new(_tenant.Object, _employees.Object, _branches.Object, _departments.Object, _designations.Object, _planLimits.Object);

    private Task<EmployeeImportPlan> Plan(params string[] rows) => Planner().PlanAsync(Csv(rows), true, CancellationToken.None);

    [Fact]
    public async Task A_good_row_resolves_names_codes_and_choices()
    {
        var plan = await Plan(Row());

        plan.CanImport.Should().BeTrue();
        var row = plan.Rows.Single();
        row.Problems.Should().BeEmpty();
        (row.Branch!.Id, row.Department!.Id, row.Designation!.Id).Should().Be((11, 21, 31));
        row.JoiningDate.Should().Be(new DateOnly(2026, 4, 1), "dates are read day first");
        (row.Gender, row.EmploymentType, row.MaritalStatus).Should().Be((Gender.Female, EmploymentType.FullTime, MaritalStatus.Single));
    }

    [Fact]
    public async Task Each_problem_is_reported_against_its_column()
    {
        var plan = await Plan(
            Row(first: "", email: "not-an-email", dob: "2015-01-01", gender: "x", type: "", branch: "Mars", department: "Sales"),
            Row(email: "b@example.test", joined: "31/31/2026", pan: "PQRSX6789K"));

        plan.CanImport.Should().BeFalse();
        plan.WithProblems.Should().Be(2);
        plan.Rows[0].Problems.Select(p => p.Field).Should().BeEquivalentTo(
            ["First name", "Email", "Gender", "Employment type", "Branch", "Department", "Date of birth"]);
        plan.Rows[1].Problems.Should().ContainSingle(p => p.Field == "Joining date" && p.Message == ImportMessages.NotADate);
    }

    [Fact]
    public async Task Duplicates_in_the_file_and_in_workora_are_caught()
    {
        _employees.Setup(r => r.GetTakenNationalIdsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string> { "ZZZZZ9999Z" });
        _employees.Setup(r => r.FindByEmailsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Person(5, "taken@example.test")]);

        var plan = await Plan(
            Row(),
            Row(email: "ASHA@example.test", pan: "abcde1234f"),
            Row(email: "taken@example.test", pan: "zzzzz9999z"));

        plan.Rows[1].Problems.Should().BeEquivalentTo(new[]
        {
            new { Field = "Email", Message = "Also on row 2." },
            new { Field = "National ID (PAN)", Message = "Also on row 2." },
        });
        plan.Rows[2].Problems.Select(p => p.Message).Should().BeEquivalentTo([EmployeeMessages.EmailAlreadyExists, EmployeeMessages.NationalIdAlreadyExists]);
    }

    [Fact]
    public async Task A_manager_must_be_an_employee_of_this_company()
    {
        _employees.Setup(r => r.FindByEmailsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Person(5, "boss@example.test"), Person(6, "elsewhere@example.test", company: 9)]);

        var plan = await Plan(
            Row(manager: "Boss@Example.test"),
            Row(email: "b@example.test", pan: "PQRSX6789K", manager: "elsewhere@example.test"));

        plan.Rows[0].ManagerId.Should().Be(5);
        plan.Rows[1].Problems.Should().ContainSingle(p => p.Field == "Manager email");
    }

    [Fact]
    public async Task Missing_columns_and_empty_files_are_whole_file_problems()
    {
        var bytes = Encoding.UTF8.GetBytes("First name,Email\nAsha,a@b.c");
        var missing = await Planner().PlanAsync(new UploadedFile(new MemoryStream(bytes), "e.csv", "text/csv", bytes.Length), true, CancellationToken.None);
        var empty = await Plan();

        missing.Problem.Should().StartWith("The file is missing these columns: Last name, National ID (PAN)");
        empty.Problem.Should().Be(ImportMessages.NoRows);
    }

    [Fact]
    public async Task A_full_plan_is_reported_before_importing()
    {
        _planLimits.Setup(p => p.EnsureSeatsAvailableAsync(1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TenantAccessException(422, "PLAN_SEAT_CAP_EXCEEDED", "Your plan has room for 0 more employees."));

        var plan = await Plan(Row());

        plan.CanImport.Should().BeFalse();
        plan.Problem.Should().Be("Your plan has room for 0 more employees.");
    }

    [Fact]
    public async Task Import_adds_every_row_with_codes_in_sequence()
    {
        var handler = new ImportEmployeesCommandHandler(Planner(), _employees.Object, _planLimits.Object, _unitOfWork.Object);

        var result = await handler.Handle(new ImportEmployeesCommand(Csv(Row(), Row(email: "b@example.test", pan: "PQRSX6789K", joined: "2025-12-01"))), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Imported.Should().Be(2);
        _added.Select(e => e.EmployeeCode).Should().Equal("EMP-2026-0008", "EMP-2025-0009");
        _added.Should().OnlyContain(e => e.CompanyId == Company && e.BranchId == 11 && e.Email.Value.EndsWith("@example.test"));
        _planLimits.Verify(p => p.EnsureSeatsAvailableAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Import_adds_nothing_when_any_row_has_a_problem()
    {
        var handler = new ImportEmployeesCommandHandler(Planner(), _employees.Object, _planLimits.Object, _unitOfWork.Object);

        var result = await handler.Handle(new ImportEmployeesCommand(Csv(Row(), Row(email: "bad"))), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be("1 of 2 rows have problems. Fix them in the file and upload it again.");
        result.Errors.Should().Contain(e => e.Field == "Row 3: Email");
        _added.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("2026-04-01", 2026, 4, 1)]
    [InlineData("1/4/2026", 2026, 4, 1)]
    [InlineData("01-04-2026", 2026, 4, 1)]
    [InlineData("1 Apr 2026", 2026, 4, 1)]
    [InlineData("45383", 2024, 4, 1)]
    public void Dates_are_read_in_the_usual_forms(string text, int year, int month, int day)
    {
        EmployeeImportColumns.ParseDate(text).Should().Be(new DateOnly(year, month, day));
    }

    [Fact]
    public void Headers_are_matched_loosely()
    {
        var found = EmployeeImportColumns.Locate(["  first NAME ", "E-mail", "PAN", "DOJ", "Something else"]);

        found[EmployeeImportColumns.FirstName].Should().Be(0);
        found[EmployeeImportColumns.Email].Should().Be(1);
        found[EmployeeImportColumns.NationalId].Should().Be(2);
        found[EmployeeImportColumns.JoiningDate].Should().Be(3);
        found.Should().HaveCount(4);
    }

    private static Employee Person(int id, string email, int company = Company)
    {
        var e = Employee.Create(company, "E" + id, "P", "K", EmailAddress.Create(email), null, "NID" + id,
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, null);
        return With(e, id);
    }

    private static T With<T>(T entity, int id) where T : class
    {
        for (var t = entity.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty("Id", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p?.SetMethod != null)
            {
                p.SetValue(entity, id);
                return entity;
            }
        }

        throw new InvalidOperationException("No Id setter");
    }
}
