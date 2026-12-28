using Microsoft.Extensions.Logging.Abstractions;
using AutoMapper;
using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Handlers;
using Workora.Application.Features.Payroll.Mappings;
using Workora.Application.Features.Payroll.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.UnitTests.Features.Payroll;

/// <summary>FR-28.1: a month is run for the whole company or branch by branch, never both.</summary>
public class PayrollRunBranchTests
{
    private const int Company = 1;
    private const int Pune = 10;
    private const int Mumbai = 11;
    private const int Month = 12;
    private const int Year = 2026;

    private readonly Mock<IPayrollRepository> _payroll = new();
    private readonly Mock<ICompanyRepository> _companies = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Mock<IPayrollRunBuilder> _builder = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<PayrollMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private readonly List<PayrollRun> _runs = new();
    private readonly Dictionary<int, Branch> _branchById = new();
    private PayrollRun? _added;
    private int _nextId = 100;

    public PayrollRunBranchTests()
    {
        _companies.Setup(c => c.GetByUuidAsync(FakeEntityIdResolver.Uuid(Company), It.IsAny<CancellationToken>())).ReturnsAsync(Company_());
        AddBranch(Pune, "Pune");
        AddBranch(Mumbai, "Mumbai");
        _branches.Setup(b => b.GetByUuidAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid uuid, CancellationToken _) => _branchById.Values.FirstOrDefault(b => b.Uuid == uuid));
        _payroll.Setup(p => p.GetRegularRunsForPeriodAsync(Company, Month, Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _runs.ToList());
        _payroll.Setup(p => p.GetWithPayslipsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _runs.FirstOrDefault(r => r.Id == id));
        _payroll.Setup(p => p.AddAsync(It.IsAny<PayrollRun>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PayrollRun r, CancellationToken _) => { r.Id = _nextId++; _added = r; return r; });
    }

    private static Company Company_()
    {
        var c = Workora.Domain.Entities.Company.Create("Acme", "ACME");
        c.Id = Company;
        c.Uuid = FakeEntityIdResolver.Uuid(Company);
        return c;
    }

    private Branch AddBranch(int id, string name, int companyId = Company, bool active = true)
    {
        var b = Branch.Create(companyId, name, name[..3], name);
        b.Id = id;
        b.Uuid = FakeEntityIdResolver.Uuid(id);
        b.IsActive = active;
        _branchById[id] = b;
        return b;
    }

    private PayrollRun Existing(int? branchId, PayrollStatus status = PayrollStatus.Calculated)
    {
        var run = PayrollRun.Create(Company, Month, Year, branchId);
        run.Id = _nextId++;
        if (branchId is int id) Set(run, "Branch", _branchById[id]);
        if (status is PayrollStatus.Approved or PayrollStatus.Disbursed) run.Approve(1);
        if (status == PayrollStatus.Disbursed) run.Disburse();
        if (status == PayrollStatus.Cancelled) run.Cancel();
        _runs.Add(run);
        return run;
    }

    private CreatePayrollRunCommandHandler Handler() =>
        new(_payroll.Object, _companies.Object, _branches.Object, _builder.Object, _unitOfWork.Object, _mapper, Mock.Of<IPayrollApprovalNotices>(),
            new FakeEntityIdResolver());

    private Task<ApiResponse<PayrollRunDetailDto>> Create(int? branchId) =>
        Handler().Handle(new CreatePayrollRunCommand(FakeEntityIdResolver.Uuid(Company), Month, Year, FakeEntityIdResolver.Uuid(branchId)), CancellationToken.None);

    [Fact]
    public async Task A_branch_cannot_be_run_once_the_company_is()
    {
        Existing(null);

        var result = await Create(Pune);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(string.Format(PayrollMessages.MonthRunForCompanyNotBranchFormat, "December 2026", "Pune"));
        result.Errors.Should().ContainSingle(e => e.Field == "BranchId");
        _added.Should().BeNull();
    }

    [Fact]
    public async Task The_company_cannot_be_run_once_branches_are()
    {
        Existing(Pune);
        Existing(Mumbai);

        var result = await Create(null);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be("December 2026 is already run branch by branch (Mumbai, Pune). Run the remaining branches one by one, "
            + "or cancel those runs to run the whole company.");
        result.Errors.Should().ContainSingle(e => e.Field == "PeriodMonth");
        _added.Should().BeNull();
    }

    [Fact]
    public async Task A_branch_is_run_once_a_month()
    {
        Existing(Pune);

        var result = await Create(Pune);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(string.Format(PayrollMessages.BranchAlreadyRunFormat, "December 2026", "Pune"));
        _added.Should().BeNull();
    }

    [Fact]
    public async Task The_company_is_run_once_a_month()
    {
        Existing(null);

        (await Create(null)).Message.Should().Be(string.Format(PayrollMessages.MonthRunForCompanyFormat, "December 2026"));
        _added.Should().BeNull();
    }

    [Fact]
    public async Task Two_different_branches_are_run_side_by_side()
    {
        Existing(Pune);

        var result = await Create(Mumbai);

        result.IsSuccess.Should().BeTrue();
        _added!.BranchId.Should().Be(Mumbai);
        _added.CompanyId.Should().Be(Company);
        _builder.Verify(b => b.BuildAsync(_added, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancelled_runs_do_not_count()
    {
        Existing(null, PayrollStatus.Cancelled);

        var branch = await Create(Pune);

        branch.IsSuccess.Should().BeTrue();
        _added!.BranchId.Should().Be(Pune);

        _runs.Add(_added);
        _added.Cancel();
        _added = null;
        var company = await Create(null);

        company.IsSuccess.Should().BeTrue();
        _added.Should().BeNull("the cancelled company-wide run is calculated again rather than another added");
        _builder.Verify(b => b.BuildAsync(It.Is<PayrollRun>(r => r.BranchId == null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Off_cycle_runs_do_not_count()
    {
        var offCycle = PayrollRun.CreateOffCycle(Company, Month, Year, "Bonus");
        offCycle.Id = 5;
        _runs.Add(offCycle);

        (await Create(Pune)).IsSuccess.Should().BeTrue();
        PayrollRunScope.Conflict(_runs, null, null, Year, Month).Should().BeNull();
    }

    [Theory]
    [InlineData(99, true, Company)]
    [InlineData(20, true, 2)]
    [InlineData(21, false, Company)]
    public async Task The_branch_must_be_an_active_branch_of_the_company(int branchId, bool active, int companyId)
    {
        if (branchId != 99) AddBranch(branchId, "Other", companyId, active);

        var result = await Create(branchId);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(PayrollMessages.ChooseActiveBranch);
        result.Errors.Should().ContainSingle(e => e.Field == "BranchId");
    }

    [Fact]
    public async Task A_cancelled_run_is_not_brought_back_over_the_runs_made_since()
    {
        var cancelled = Existing(null, PayrollStatus.Cancelled);
        Existing(Pune);

        var result = await new ProcessPayrollRunCommandHandler(_payroll.Object, _builder.Object, _unitOfWork.Object, _mapper, Mock.Of<IPayrollApprovalNotices>(),
            new FakeEntityIdResolver())
            .Handle(new ProcessPayrollRunCommand(cancelled.Id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().StartWith("December 2026 is already run branch by branch (Pune)");
        _builder.Verify(b => b.BuildAsync(It.IsAny<PayrollRun>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void The_branch_must_be_a_valid_id_when_given()
    {
        var validator = new CreatePayrollRunCommandValidator();
        validator.Validate(new CreatePayrollRunCommand(FakeEntityIdResolver.Uuid(Company), 1, 2026, Guid.Empty)).Errors.Should().Contain(e => e.PropertyName == "BranchId");
        validator.Validate(new CreatePayrollRunCommand(FakeEntityIdResolver.Uuid(Company), 1, 2026)).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Runs_name_their_branch()
    {
        var run = Existing(Pune);

        var dto = await _mapper.Map<PayrollRunDto>(run).WithUuidsAsync(run, new FakeEntityIdResolver(), CancellationToken.None);

        dto.BranchId.Should().Be(FakeEntityIdResolver.Uuid(Pune), "only the branch uuid leaves the API");
        dto.CompanyId.Should().Be(FakeEntityIdResolver.Uuid(Company));
        dto.BranchName.Should().Be("Pune");
        _mapper.Map<PayrollRunDetailDto>(Existing(null, PayrollStatus.Cancelled)).BranchName.Should().BeNull();
        PayrollApprovalView.MonthName(run).Should().Be("December 2026 (Pune)");
    }

    [Fact]
    public async Task A_branch_run_pays_only_the_branch_s_people()
    {
        var people = new[]
        {
            Person(1, Pune), Person(2, Pune), Person(3, Mumbai),
            Person(4, Pune, companyId: 2),
            Person(5, Pune, hired: new DateOnly(2027, 1, 1))
        };

        var branchRun = await Calculate(PayrollRun.Create(Company, Month, Year, Pune), people);
        var companyRun = await Calculate(PayrollRun.Create(Company, Month, Year), people);

        branchRun.WithoutSalary.Should().Be(2, "Pune's two people employed in December, not Mumbai's, another company's or a later joiner");
        companyRun.WithoutSalary.Should().Be(3);
    }

    [Fact]
    public void Coverage_shows_each_branch_with_its_people_and_run()
    {
        var pune = Existing(Pune, PayrollStatus.Approved);
        Existing(Mumbai, PayrollStatus.Cancelled);
        var closed = AddBranch(12, "Nagpur", active: false);
        var people = new[] { Person(1, Pune), Person(2, Pune), Person(3, Mumbai), Person(4, closed.Id), Person(5, Pune, companyId: 2) };

        var coverage = PayrollCoverage.Build(Company, Year, Month, _runs, _branchById.Values, people);

        coverage.Mode.Should().Be(PayrollRunLimits.ModeBranches);
        coverage.CompanyRun.Should().BeNull();
        coverage.Branches.Select(b => (b.BranchName, b.EmployeeCount, b.Run?.RunId)).Should().Equal(
            ("Mumbai", 1, (int?)null), ("Pune", 2, pune.Id));
        coverage.Branches.Single(b => b.BranchId == FakeEntityIdResolver.Uuid(Pune)).Run!.Status.Should().Be(PayrollStatus.Approved);
        coverage.EmployeesWithoutBranch.Should().Be(1, "the person in the closed Nagpur branch can only be paid by a company-wide run");
    }

    [Fact]
    public void Coverage_of_a_month_run_for_the_company_or_not_at_all()
    {
        PayrollCoverage.Build(Company, Year, Month, _runs, _branchById.Values, Array.Empty<Employee>()).Mode.Should().Be(PayrollRunLimits.ModeNone);

        var whole = Existing(null);
        var coverage = PayrollCoverage.Build(Company, Year, Month, _runs, _branchById.Values, Array.Empty<Employee>());

        coverage.Mode.Should().Be(PayrollRunLimits.ModeCompany);
        coverage.CompanyRun!.RunId.Should().Be(whole.Id);
        coverage.CompanyRun.Uuid.Should().Be(whole.Uuid);
        coverage.Branches.Should().OnlyContain(b => b.Run == null);
    }

    [Fact]
    public async Task An_off_cycle_run_needs_one_locked_run_of_the_month()
    {
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(t => t.HasTenant).Returns(true);
        tenant.Setup(t => t.CompanyId).Returns(Company);
        tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        var employee = Person(1, Pune);
        _payroll.Setup(p => p.GetCompanyEmployeesAsync(Company, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Employee> { employee });
        Existing(Pune, PayrollStatus.Approved);
        Existing(Mumbai);

        var result = await new CreateOffCycleRunCommandHandler(_payroll.Object, tenant.Object, _unitOfWork.Object, _mapper, Mock.Of<IPayrollApprovalNotices>(),
            new FakeEntityIdResolver())
            .Handle(new CreateOffCycleRunCommand(Month, Year, "Missed bonus", new[] { new OffCycleLineInput(employee.Uuid, "Bonus", ComponentType.Earning, 100) }),
                CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _added!.IsOffCycle.Should().BeTrue();
        _added.BranchId.Should().BeNull();
    }

    private static async Task<PayrollRunBuilder.Calculation> Calculate(PayrollRun run, IReadOnlyList<Employee> people)
    {
        var employees = new Mock<IEmployeeRepository>();
        employees.Setup(e => e.GetExportListAsync(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<EmploymentStatus?>(),
            It.IsAny<int?>(), It.IsAny<CancellationToken>())).ReturnsAsync(people);
        var overtime = new Mock<IOvertimeRequestRepository>();
        overtime.Setup(o => o.GetPayableAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<OvertimeRequest>());
        var claims = new Mock<IExpenseClaimRepository>();
        claims.Setup(c => c.GetPayableAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ExpenseClaim>());
        var loans = new Mock<ILoanRepository>();
        loans.Setup(l => l.GetDueEmisAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<LoanEmiSchedule>());
        var encashments = new Mock<ILeaveEncashmentRepository>();
        encashments.Setup(e => e.GetPayableAsync(It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<LeaveEncashment>());
        var arrears = new Mock<ISalaryArrearRepository>();
        arrears.Setup(a => a.GetPayableAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SalaryArrear>());
        var lossOfPay = new Mock<ILossOfPayReader>();
        lossOfPay.Setup(l => l.ForMonthAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<Employee>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());

        var builder = new PayrollRunBuilder(employees.Object, Mock.Of<ISalaryStructureRepository>(), loans.Object, claims.Object, overtime.Object,
            Mock.Of<ICompanySettings>(), Mock.Of<IPayrollRepository>(), Mock.Of<ITaxDeclarationRepository>(), lossOfPay.Object, encashments.Object,
            arrears.Object);
        return await builder.CalculateAsync(run, CancellationToken.None);
    }

    private static Employee Person(int id, int branchId, int companyId = Company, DateOnly? hired = null)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", companyId);
        Set(e, "BranchId", branchId);
        Set(e, "EmployeeCode", $"E{id:000}");
        Set(e, "FirstName", $"Person {id}");
        Set(e, "LastName", "");
        Set(e, "HireDate", hired ?? new DateOnly(2020, 1, 1));
        return e;
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }

        throw new InvalidOperationException(name);
    }
}
