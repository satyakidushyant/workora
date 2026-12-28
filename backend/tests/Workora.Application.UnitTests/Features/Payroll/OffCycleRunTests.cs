using Microsoft.Extensions.Logging.Abstractions;
using AutoMapper;
using FluentAssertions;
using Moq;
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

namespace Workora.Application.UnitTests.Features.Payroll;

public class OffCycleRunTests
{
    private const int Company = 3;
    private readonly Mock<IPayrollRepository> _payroll = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<PayrollMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private PayrollRun? _added;

    public OffCycleRunTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _payroll.Setup(p => p.GetCompanyEmployeesAsync(Company, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, IReadOnlyCollection<int> ids, CancellationToken _) => ids.Where(i => i is > 0 and < 100).Select(i => Person(i, $"Person {i}")).ToList());
        _payroll.Setup(p => p.GetRegularRunsForPeriodAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PayrollRun>());
        _payroll.Setup(p => p.AddAsync(It.IsAny<PayrollRun>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PayrollRun r, CancellationToken _) => { _added = r; return r; });
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private static Employee Person(int id, string first)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(e, "CompanyId", Company);
        Set(e, "EmployeeCode", $"E{id:000}");
        Set(e, "FirstName", first);
        Set(e, "LastName", "");
        return e;
    }

    private void Regular(PayrollStatus status)
    {
        var run = PayrollRun.Create(Company, 3, 2027);
        if (status is PayrollStatus.Approved or PayrollStatus.Disbursed) run.Approve(1);
        if (status == PayrollStatus.Disbursed) run.Disburse();
        if (status == PayrollStatus.Cancelled) run.Cancel();
        _payroll.Setup(p => p.GetRegularRunsForPeriodAsync(Company, 3, 2027, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { run });
    }

    private CreateOffCycleRunCommandHandler Handler() => new(_payroll.Object, _tenant.Object, _unitOfWork.Object, _mapper, Mock.Of<IPayrollApprovalNotices>(),
        new FakeEntityIdResolver());

    private static CreateOffCycleRunCommand Command(params OffCycleLineInput[] lines) => new(3, 2027, " Missed March arrears ", lines);

    [Theory]
    [InlineData(PayrollStatus.Approved)]
    [InlineData(PayrollStatus.Disbursed)]
    public async Task A_locked_month_gets_one_payslip_per_employee(PayrollStatus status)
    {
        Regular(status);

        var result = await Handler().Handle(Command(
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Arrears", ComponentType.Earning, 2000),
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Excess paid", ComponentType.Deduction, 500),
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(2), "Bonus missed", ComponentType.Earning, 1000.456m)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _added!.RunType.Should().Be(PayrollRunType.OffCycle);
        _added.Reason.Should().Be("Missed March arrears");
        _added.Status.Should().Be(PayrollStatus.Calculated);
        _added.Payslips.Should().HaveCount(2);
        var first = _added.Payslips.Single(p => p.EmployeeId == 1);
        first.GrossSalary.Should().Be(2000);
        first.TotalDeductions.Should().Be(500);
        first.NetSalary.Should().Be(1500);
        first.Items.Select(i => i.ComponentCode).Should().Equal(CreateOffCycleRunCommandHandler.EarningCode, CreateOffCycleRunCommandHandler.DeductionCode);
        _added.Payslips.Single(p => p.EmployeeId == 2).NetSalary.Should().Be(1000.46m);
        _added.TotalNetPay.Should().Be(2500.46m);
        result.Data!.Payslips.Select(p => (p.EmployeeId, p.EmployeeCode)).Should().BeEquivalentTo(new[] { (FakeEntityIdResolver.Uuid(1), "E001"), (FakeEntityIdResolver.Uuid(2), "E002") });
    }

    [Theory]
    [InlineData(PayrollStatus.Calculated)]
    [InlineData(PayrollStatus.Cancelled)]
    public async Task A_month_not_locked_is_refused(PayrollStatus status)
    {
        Regular(status);

        var result = await Handler().Handle(Command(new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Arrears", ComponentType.Earning, 100)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Field == "PeriodMonth");
        _added.Should().BeNull();
    }

    [Fact]
    public async Task A_month_without_payroll_is_refused()
    {
        var result = await Handler().Handle(Command(new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Arrears", ComponentType.Earning, 100)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Employees_of_another_company_are_refused()
    {
        Regular(PayrollStatus.Approved);

        var result = await Handler().Handle(Command(new OffCycleLineInput(FakeEntityIdResolver.Uuid(150), "Arrears", ComponentType.Earning, 100)), CancellationToken.None);

        result.Errors.Should().Contain(e => e.Field == "Lines");
        _added.Should().BeNull();
    }

    [Fact]
    public async Task An_unknown_employee_next_to_a_known_one_is_refused()
    {
        Regular(PayrollStatus.Approved);

        var result = await Handler().Handle(Command(
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Arrears", ComponentType.Earning, 100),
            new OffCycleLineInput(Guid.NewGuid(), "Arrears", ComponentType.Earning, 100)), CancellationToken.None);

        result.Errors.Should().Contain(e => e.Field == "Lines");
        _added.Should().BeNull();
    }

    [Fact]
    public async Task Net_pay_cannot_go_below_zero()
    {
        Regular(PayrollStatus.Approved);

        var result = await Handler().Handle(Command(
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Arrears", ComponentType.Earning, 100),
            new OffCycleLineInput(FakeEntityIdResolver.Uuid(1), "Recovery", ComponentType.Deduction, 300)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("Person 1");
    }

    [Fact]
    public async Task An_off_cycle_run_is_never_recalculated()
    {
        var run = PayrollRun.CreateOffCycle(Company, 3, 2027, "Fix");
        _payroll.Setup(p => p.GetWithPayslipsAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(run);
        var builder = new Mock<IPayrollRunBuilder>();

        var result = await new ProcessPayrollRunCommandHandler(_payroll.Object, builder.Object, _unitOfWork.Object, _mapper, Mock.Of<IPayrollApprovalNotices>(),
            new FakeEntityIdResolver())
            .Handle(new ProcessPayrollRunCommand(FakeEntityIdResolver.Uuid(9)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        builder.Verify(b => b.BuildAsync(It.IsAny<PayrollRun>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Payslips_say_they_are_off_cycle()
    {
        var run = PayrollRun.CreateOffCycle(Company, 3, 2027, "Fix");
        var slip = Payslip.Create(0, 1, "E001", "Asha", 10, 0, 10, Array.Empty<PayslipItem>());
        Set(slip, "PayrollRun", run);

        _mapper.Map<PayslipDto>(slip).IsOffCycle.Should().BeTrue();
        _mapper.Map<PayrollRunDto>(run).RunType.Should().Be(PayrollRunType.OffCycle);
        _mapper.Map<PayrollRunDto>(run).Reason.Should().Be("Fix");
    }

    [Fact]
    public void The_reason_and_each_line_are_checked()
    {
        var validator = new CreateOffCycleRunCommandValidator();
        validator.Validate(new CreateOffCycleRunCommand(13, 2027, " ", Array.Empty<OffCycleLineInput>())).Errors.Select(e => e.PropertyName)
            .Should().Contain(new[] { "PeriodMonth", "Reason", "Lines" });
        validator.Validate(new CreateOffCycleRunCommand(3, 2027, "Fix", new[] { new OffCycleLineInput(Guid.Empty, "", (ComponentType)9, 0) }))
            .Errors.Select(e => e.PropertyName).Should().Contain(new[] { "Lines[0].EmployeeId", "Lines[0].Name", "Lines[0].Type", "Lines[0].Amount" });
    }
}
