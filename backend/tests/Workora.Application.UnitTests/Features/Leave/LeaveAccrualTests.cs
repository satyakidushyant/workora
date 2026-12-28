using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Leave;

public class LeaveAccrualTests
{
    private const int Company = 3;
    private static readonly DateOnly March = new(2027, 3, 10);

    private readonly Mock<ILeaveRequestRepository> _leaveRequests = new();
    private readonly Mock<ILeaveBalanceRepository> _balances = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<LeaveBalance> _added = new();

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private static LeaveType Type(int id, decimal quota, LeaveAccrualMethod method, decimal carry = 0)
    {
        var t = LeaveType.Create(Company, $"Type {id}", $"T{id}", quota);
        t.SetAccrualPolicy(method, carry);
        Set(t, "Id", id);
        return t;
    }

    private static Employee Person(int id, DateOnly hired)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", Company);
        Set(e, "HireDate", hired);
        return e;
    }

    [Theory]
    [InlineData(2026, 12)]
    [InlineData(2027, 3)]
    [InlineData(2028, 0)]
    public void Months_credited_depend_on_the_year(int year, int months)
    {
        LeaveAccrual.MonthsCredited(year, March).Should().Be(months);
    }

    [Fact]
    public void A_monthly_type_credits_a_twelfth_each_month()
    {
        var monthly = Type(1, 18, LeaveAccrualMethod.Monthly);
        var yearly = Type(2, 18, LeaveAccrualMethod.Yearly);

        LeaveAccrual.Opening(monthly, 2027, March).Should().Be(4.5m);
        LeaveAccrual.Opening(monthly, 2028, March).Should().Be(0m);
        LeaveAccrual.Opening(yearly, 2027, March).Should().Be(18m);
        LeaveAccrual.Entitlement(Type(3, 10, LeaveAccrualMethod.Monthly), 1).Should().Be(0.83m);
    }

    [Fact]
    public void A_monthly_balance_is_topped_up_for_months_not_yet_credited()
    {
        var monthly = Type(1, 12, LeaveAccrualMethod.Monthly);
        var balance = LeaveAccrual.NewBalance(7, monthly, 2027, new DateOnly(2027, 1, 5));
        balance.AllocatedDays.Should().Be(1m);
        balance.AccruedThroughMonth.Should().Be(1);

        LeaveAccrual.TopUp(balance, monthly, March).Should().Be(2m);
        balance.AllocatedDays.Should().Be(3m);
        LeaveAccrual.TopUp(balance, monthly, March).Should().Be(0m);
        balance.AllocatedDays.Should().Be(3m);
    }

    [Fact]
    public void A_yearly_balance_is_never_topped_up()
    {
        var yearly = Type(2, 12, LeaveAccrualMethod.Yearly);
        var balance = LeaveAccrual.NewBalance(7, yearly, 2027, March);

        LeaveAccrual.TopUp(balance, yearly, new DateOnly(2027, 12, 1)).Should().Be(0m);
        balance.AllocatedDays.Should().Be(12m);
    }

    [Fact]
    public void Carry_forward_is_the_unused_days_up_to_the_limit()
    {
        var type = Type(1, 12, LeaveAccrualMethod.Yearly, carry: 5);
        var used = LeaveBalance.Create(7, 1, 2026, 12, usedDays: 10);
        var unused = LeaveBalance.Create(8, 1, 2026, 12, usedDays: 1);
        var over = LeaveBalance.Create(9, 1, 2026, 12, usedDays: 14);

        LeaveAccrual.CarryForward(type, used).Should().Be(2m);
        LeaveAccrual.CarryForward(type, unused).Should().Be(5m);
        LeaveAccrual.CarryForward(type, over).Should().Be(0m);
        LeaveAccrual.CarryForward(type, null).Should().Be(5m);
        LeaveAccrual.CarryForward(Type(2, 12, LeaveAccrualMethod.Yearly), null).Should().Be(0m);
    }

    private LeaveAccrualProcessor Processor(IReadOnlyList<LeaveType> types, IReadOnlyList<Employee> people,
        List<LeaveBalance> current, List<LeaveBalance> previous)
    {
        _leaveRequests.Setup(r => r.GetLeaveTypesAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(types);
        _balances.Setup(r => r.GetEmployeesOnBooksAsync(Company, March, It.IsAny<CancellationToken>())).ReturnsAsync(people);
        _balances.Setup(r => r.GetCompanyBalancesAsync(Company, 2027, It.IsAny<CancellationToken>())).ReturnsAsync(() => current.Concat(_added).ToList());
        _balances.Setup(r => r.GetCompanyBalancesAsync(Company, 2026, It.IsAny<CancellationToken>())).ReturnsAsync(previous);
        _balances.Setup(r => r.AddAsync(It.IsAny<LeaveBalance>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LeaveBalance b, CancellationToken _) => { _added.Add(b); return b; });
        return new LeaveAccrualProcessor(_leaveRequests.Object, _balances.Object, _unitOfWork.Object,
            Mock.Of<ILeaveYears>(y => y.ForCompanyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()) == Task.FromResult(LeaveYear.Calendar)));
    }

    [Fact]
    public async Task The_run_carries_forward_once_and_tops_up_monthly_balances()
    {
        var carry = Type(1, 12, LeaveAccrualMethod.Yearly, carry: 5);
        var monthly = Type(2, 12, LeaveAccrualMethod.Monthly);
        var asha = Person(10, new DateOnly(2024, 1, 15));
        var newcomer = Person(11, new DateOnly(2027, 2, 1));
        var ashaMonthly = LeaveBalance.Create(10, 2, 2027, 1, accruedThroughMonth: 1);
        var current = new List<LeaveBalance> { ashaMonthly };
        var previous = new List<LeaveBalance> { LeaveBalance.Create(10, 1, 2026, 12, usedDays: 9) };
        var processor = Processor(new[] { carry, monthly }, new[] { asha, newcomer }, current, previous);

        var first = await processor.RunAsync(Company, March, CancellationToken.None);

        first.BalancesCarried.Should().Be(1);
        first.DaysCarried.Should().Be(3m);
        first.BalancesCredited.Should().Be(1);
        first.DaysCredited.Should().Be(2m);
        ashaMonthly.AllocatedDays.Should().Be(3m);
        _added.Should().ContainSingle(b => b.EmployeeId == 10 && b.LeaveTypeId == 1);
        _added[0].AllocatedDays.Should().Be(15m);
        _added[0].CarriedForwardDays.Should().Be(3m);

        var second = await processor.RunAsync(Company, March, CancellationToken.None);
        second.BalancesCarried.Should().Be(0);
        second.BalancesCredited.Should().Be(0);
        _added.Should().HaveCount(1);
        _added[0].AllocatedDays.Should().Be(15m);
    }

    [Fact]
    public async Task Types_without_monthly_credit_or_carry_forward_are_left_alone()
    {
        var processor = Processor(new[] { Type(1, 12, LeaveAccrualMethod.Yearly) }, new[] { Person(10, new DateOnly(2024, 1, 15)) }, new(), new());

        var result = await processor.RunAsync(Company, March, CancellationToken.None);

        result.BalancesCarried.Should().Be(0);
        _balances.Verify(r => r.GetEmployeesOnBooksAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Validators_check_the_credit_method_and_carry_forward()
    {
        new CreateLeaveTypeCommandValidator().Validate(new CreateLeaveTypeCommand(FakeEntityIdResolver.Uuid(Company), "Casual", "CL", 12, false, false, null, true, (LeaveAccrualMethod)9, -1))
            .Errors.Select(e => e.PropertyName).Should().Contain(new[] { "AccrualMethod", "CarryForwardLimit" });
        new UpdateLeaveTypeCommandValidator().Validate(new UpdateLeaveTypeCommand(FakeEntityIdResolver.Uuid(1), "Casual", "CL", 12, false, false, null, true, null, null, 400))
            .Errors.Select(e => e.PropertyName).Should().Contain("CarryForwardLimit");
    }
}
