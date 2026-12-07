using FluentAssertions;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Payroll;

public class LossOfPayTests
{
    // March 2027: the 1st is a Monday; Sundays are the 7th, 14th, 21st and 28th.
    private static readonly DateOnly First = new(2027, 3, 1);
    private static readonly DateOnly Last = new(2027, 3, 31);
    private static readonly WeeklyOff Sundays = WeeklyOff.Parse("Sunday");
    private static readonly IReadOnlySet<DateOnly> Holi = new HashSet<DateOnly> { new(2027, 3, 15) };

    private static DateOnly D(int day) => new(2027, 3, day);

    private static decimal Days(IEnumerable<LossOfPay.Leave>? leaves = null, IEnumerable<LossOfPay.Mark>? marks = null, DateOnly? from = null) =>
        LossOfPay.Days(from ?? First, Last, leaves ?? Array.Empty<LossOfPay.Leave>(), marks ?? Array.Empty<LossOfPay.Mark>(), Holi, Sundays);

    [Fact]
    public void Unpaid_leave_counts_its_working_days()
    {
        Days(new[] { new LossOfPay.Leave(D(5), D(8), 3m, false) }).Should().Be(3m);
    }

    [Fact]
    public void Paid_leave_is_not_loss_of_pay()
    {
        Days(new[] { new LossOfPay.Leave(D(5), D(8), 3m, true) }).Should().Be(0m);
    }

    [Fact]
    public void An_unpaid_half_day_counts_half()
    {
        Days(new[] { new LossOfPay.Leave(D(10), D(10), 0.5m, false) }).Should().Be(0.5m);
    }

    [Fact]
    public void Holidays_inside_unpaid_leave_are_not_counted()
    {
        Days(new[] { new LossOfPay.Leave(D(13), D(16), 2m, false) }).Should().Be(2m);
    }

    [Fact]
    public void Absences_count_a_day_and_half_days_half()
    {
        Days(marks: new[]
        {
            new LossOfPay.Mark(D(2), AttendanceStatus.Absent),
            new LossOfPay.Mark(D(3), AttendanceStatus.HalfDay),
            new LossOfPay.Mark(D(4), AttendanceStatus.Present),
        }).Should().Be(1.5m);
    }

    [Fact]
    public void Absences_on_days_off_holidays_or_leave_are_not_counted()
    {
        var leaves = new[] { new LossOfPay.Leave(D(5), D(5), 1m, true), new LossOfPay.Leave(D(9), D(9), 1m, false) };
        var marks = new[]
        {
            new LossOfPay.Mark(D(5), AttendanceStatus.Absent),
            new LossOfPay.Mark(D(7), AttendanceStatus.Absent),
            new LossOfPay.Mark(D(9), AttendanceStatus.Absent),
            new LossOfPay.Mark(D(15), AttendanceStatus.Absent),
        };

        // Only the unpaid leave on the 9th counts, once.
        Days(leaves, marks).Should().Be(1m);
    }

    [Fact]
    public void Only_days_employed_count()
    {
        var leaves = new[] { new LossOfPay.Leave(D(8), D(12), 5m, false) };
        var marks = new[] { new LossOfPay.Mark(D(2), AttendanceStatus.Absent) };

        Days(leaves, marks, from: D(10)).Should().Be(3m);
    }

    [Fact]
    public void Paid_days_with_loss_of_pay_reduce_the_basic()
    {
        var result = PayrollCalculator.Calculate(31000m, Array.Empty<PayrollCalculator.ComponentInput>(), 29.5m, 31);

        result.PaidDays.Should().Be(29.5m);
        result.Gross.Should().Be(29500m);
    }

    [Fact]
    public void Leave_types_are_paid_unless_marked_unpaid()
    {
        var casual = LeaveType.Create(1, "Casual", "CL", 12);
        var lop = LeaveType.Create(1, "Loss of Pay", "LOP", 0, allowNegativeBalance: true, isPaid: false);

        casual.IsPaid.Should().BeTrue();
        lop.IsPaid.Should().BeFalse();
        casual.SetPaid(false);
        casual.IsPaid.Should().BeFalse();
    }
}
