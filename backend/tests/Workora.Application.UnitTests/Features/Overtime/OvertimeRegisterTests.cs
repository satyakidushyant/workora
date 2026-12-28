using FluentAssertions;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Overtime.Queries;
using Workora.Application.Features.Overtime.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;

namespace Workora.Application.UnitTests.Features.Overtime;

public class OvertimeRegisterTests
{
    private static int _nextId = 100;

    private static T New<T>() => (T)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private static Employee Person(int id, string code, string first, string last, string? department)
    {
        var e = New<Employee>();
        Set(e, "Id", id);
        Set(e, "EmployeeCode", code);
        Set(e, "FirstName", first);
        Set(e, "LastName", last);
        if (department != null)
        {
            var d = New<Department>();
            Set(d, "Name", department);
            Set(e, "Department", d);
        }
        return e;
    }

    private static OvertimeRequest Ot(Employee e, int day, int startHour, int endHour, int? paidByRun = null, decimal amount = 0m)
    {
        var o = OvertimeRequest.Create(1, e.Id, new DateOnly(2026, 11, day), new TimeOnly(startHour, 0), new TimeOnly(endHour, 0), "Release");
        Set(o, "Id", _nextId++);
        Set(o, "Employee", e);
        o.Approve(9, null);
        if (paidByRun is int run) o.MarkAsPaid(run, amount);
        return o;
    }

    private static readonly Dictionary<int, Guid> Runs = new() { [7] = FakeEntityIdResolver.Uuid(7) };
    private static readonly Employee Ravi = Person(2, "EMP-2", "Ravi", "Shah", "Engineering");
    private static readonly Employee Asha = Person(1, "EMP-1", "Asha", "K", "Support");

    [Fact]
    public void Groups_by_employee_by_name_with_paid_and_awaiting_hours()
    {
        var items = new[] { Ot(Ravi, 3, 18, 21, 7, 900m), Ot(Asha, 10, 18, 20), Ot(Ravi, 1, 18, 20, 7, 600m), Ot(Ravi, 20, 18, 19) };

        var r = OvertimeRegister.Build(2026, 11, items, new Dictionary<int, (int, int)> { [7] = (11, 2026) }, Runs, 2);

        r.Rows.Select(x => x.EmployeeName).Should().Equal("Asha K", "Ravi Shah");
        var ravi = r.Rows[1];
        ravi.Hours.Should().Be(6m);
        ravi.PaidHours.Should().Be(5m);
        ravi.PaidAmount.Should().Be(1500m);
        ravi.AwaitingHours.Should().Be(1m);
        ravi.DepartmentName.Should().Be("Engineering");
        ravi.Lines.Select(l => l.Date.Day).Should().Equal(1, 3, 20);
        ravi.Lines[0].PaidInMonth.Should().Be(11);
        ravi.Lines[0].PayrollRunId.Should().Be(FakeEntityIdResolver.Uuid(7));
        ravi.Lines[2].PayrollRunId.Should().BeNull();
        ravi.Lines[2].Amount.Should().BeNull();
        r.ApprovedHours.Should().Be(8m);
        r.PaidAmount.Should().Be(1500m);
        r.AwaitingHours.Should().Be(3m);
        r.PendingRequests.Should().Be(2);
    }

    [Fact]
    public void A_line_paid_by_a_run_that_is_not_found_still_counts_as_paid()
    {
        var r = OvertimeRegister.Build(2026, 11, new[] { Ot(Ravi, 3, 18, 21, 99, 900m) }, new Dictionary<int, (int, int)>(), Runs, 0);

        r.Rows[0].Lines[0].PayrollRunId.Should().Be(Guid.Empty, "null would mean it still waits for payroll");
        r.PaidHours.Should().Be(3m);
        r.AwaitingHours.Should().Be(0m);
    }

    [Fact]
    public void An_empty_month_has_no_rows()
    {
        var r = OvertimeRegister.Build(2026, 11, Array.Empty<OvertimeRequest>(), new Dictionary<int, (int, int)>(), Runs, 0);

        r.Rows.Should().BeEmpty();
        r.ApprovedHours.Should().Be(0m);
        OvertimeRegister.ToCsv(r).Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().HaveCount(2);
    }

    [Fact]
    public void Csv_has_a_line_per_request_and_a_total()
    {
        var r = OvertimeRegister.Build(2026, 11, new[] { Ot(Ravi, 3, 18, 21, 7, 900m), Ot(Ravi, 20, 18, 19) },
            new Dictionary<int, (int, int)> { [7] = (12, 2026) }, Runs, 0);

        var lines = OvertimeRegister.ToCsv(r).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        lines[0].Should().StartWith("Employee code,Employee,Department,Date");
        lines[1].Should().Be("EMP-2,Ravi Shah,Engineering,2026-11-03,18:00,21:00,3,Paid,December 2026,900.00");
        lines[2].Should().Be("EMP-2,Ravi Shah,Engineering,2026-11-20,18:00,19:00,1,Awaiting payroll,,");
        lines[3].Should().Be("Total,,,,,,4,,,900.00");
        OvertimeRegister.FileName(2026, 11).Should().Be("Overtime_register_2026_11.csv");
    }

    [Theory]
    [InlineData("Shah, Ravi", "\"Shah, Ravi\"")]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("Plain", "Plain")]
    public void Csv_fields_are_quoted_and_formulas_neutralised(string value, string expected)
    {
        OvertimeRegister.Field(value).Should().Be(expected);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 5)]
    public void The_month_and_year_must_be_real(int year, int month)
    {
        new GetOvertimeRegisterQueryValidator().Validate(new GetOvertimeRegisterQuery(year, month)).IsValid.Should().BeFalse();
        new ExportOvertimeRegisterQueryValidator().Validate(new ExportOvertimeRegisterQuery(year, month)).IsValid.Should().BeFalse();
    }
}
