using FluentAssertions;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Application.Features.FieldTracking.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Xunit;

namespace Workora.Application.UnitTests.Features.FieldTracking;

public class FieldRulesTests
{
    private static readonly DateTimeOffset T0 = new(2027, 3, 1, 4, 0, 0, TimeSpan.Zero);
    private static GeoPoint P(double lat, double lon, double minutes, double? accuracy = null) => new((decimal)lat, (decimal)lon, T0.AddMinutes(minutes), accuracy);

    [Fact]
    public void Mumbai_to_Pune_is_about_120_km()
    {
        FieldRoute.DistanceKm(P(19.0760, 72.8777, 0), P(18.5204, 73.8567, 0)).Should().BeApproximately(120, 2);
        FieldRoute.RouteKm(new[] { P(18.5204, 73.8567, 180), P(19.0760, 72.8777, 0) }).Should().BeApproximately(120m, 2m);
    }

    [Fact]
    public void Jitter_while_standing_still_adds_nothing_but_a_slow_walk_still_counts()
    {
        var still = Enumerable.Range(0, 20).Select(i => P(19.0760 + (i % 2) * 0.0001, 72.8777, i * 2));
        FieldRoute.RouteKm(still).Should().Be(0);

        // 20 steps of about 11 m each in one direction: about 0.22 km, counted once the person is 25 m away
        var walk = Enumerable.Range(0, 21).Select(i => P(19.0760 + i * 0.0001, 72.8777, i));
        FieldRoute.RouteKm(walk).Should().BeApproximately(0.22m, 0.03m);
    }

    [Fact]
    public void A_jump_too_fast_to_be_real_and_inaccurate_points_are_left_out()
    {
        var points = new[]
        {
            P(19.0760, 72.8777, 0),
            P(28.6139, 77.2090, 1),               // Delhi a minute later: a bad fix
            P(19.0860, 72.8777, 10, accuracy: 900), // too inaccurate
            P(19.0860, 72.8777, 20),               // about 1.1 km north
        };
        FieldRoute.RouteKm(points).Should().BeApproximately(1.11m, 0.02m);
    }

    [Fact]
    public void Days_run_on_India_time()
    {
        FieldDay.Today(new DateTimeOffset(2027, 3, 1, 19, 0, 0, TimeSpan.Zero)).Should().Be(new DateOnly(2027, 3, 2));
        var (from, to) = FieldDay.Bounds(new DateOnly(2027, 3, 2));
        from.UtcDateTime.Should().Be(new DateTime(2027, 3, 1, 18, 30, 0));
        (to - from).Should().Be(TimeSpan.FromDays(1));
    }

    [Fact]
    public void Managers_see_only_their_reports_and_field_managers_see_everyone()
    {
        var manager = new FieldActor(EmployeeId: 5, CanManage: false, CanView: true);
        manager.CanSee(Person(9, managerId: 5)).Should().BeTrue();
        manager.CanSee(Person(10, managerId: 6)).Should().BeFalse();
        manager.CanSee(Person(5)).Should().BeTrue();
        manager.ListScope().Should().Be((true, (int?)5));

        new FieldActor(5, CanManage: true, CanView: true).ListScope().Should().Be((true, (int?)null));
        var employee = new FieldActor(9, false, false);
        employee.CanSee(Person(10, managerId: 9)).Should().BeFalse();
        employee.ListScope().Allowed.Should().BeFalse();
    }

    [Fact]
    public void A_visit_checks_out_once()
    {
        var visit = FieldVisit.CheckIn(3, 7, " Acme ", " Demo ", 19m, 72m, "  ", T0, 1.5m);
        visit.ClientName.Should().Be("Acme");
        visit.CheckInAddress.Should().BeEmpty();
        visit.CheckOut(null, null, "  ", T0.AddHours(1));
        visit.IsOpen.Should().BeFalse();
        visit.MeetingNotes.Should().BeNull();
        visit.Invoking(v => v.CheckOut(null, null, null, T0.AddHours(2))).Should().Throw<DomainException>();
    }

    [Fact]
    public void The_board_puts_everyone_with_activity_on_it()
    {
        var asha = Person(7, first: "Asha");
        var ravi = Person(8, first: "Ravi");
        var visit = FieldVisit.CheckIn(3, 7, "Acme", "Demo", 19.0860m, 72.8777m, null, T0.AddMinutes(30), 0);
        Set(visit, "Employee", asha);
        var ping1 = FieldGpsPing.Create(3, 7, 19.0760m, 72.8777m, T0, 10, 80);
        var ping2 = FieldGpsPing.Create(3, 8, 18.52m, 73.85m, T0.AddMinutes(5), 10, null);
        Set(ping1, "Employee", asha);
        Set(ping2, "Employee", ravi);

        var board = FieldDayBuilder.Board(new DateOnly(2027, 3, 1), new[] { visit }, new[] { ping1, ping2 }, T0.AddMinutes(35), isToday: true, canManage: true);

        board.People.Select(p => p.EmployeeName).Should().Equal("Asha K", "Ravi K");
        var a = board.People[0];
        a.OpenVisitClient.Should().Be("Acme");
        a.Online.Should().BeTrue();
        a.Km.Should().BeApproximately(1.11m, 0.02m);
        a.Battery.Should().Be(80);
        board.People[1].Online.Should().BeFalse();
        board.OnVisit.Should().Be(1);
        board.Online.Should().Be(1);
    }

    [Fact]
    public void Validators_check_locations_and_ranges()
    {
        new CheckInCommandValidator().Validate(new CheckInCommand("", "Demo", 91, 72)).Errors.Select(e => e.PropertyName)
            .Should().BeEquivalentTo("ClientName", "Latitude");
        new CheckOutCommandValidator().Validate(new CheckOutCommand(FakeEntityIdResolver.Uuid(1), null, 19, null)).IsValid.Should().BeFalse();
        new CheckOutCommandValidator().Validate(new CheckOutCommand(FakeEntityIdResolver.Uuid(1), null, null, null)).IsValid.Should().BeTrue();
        new RecordPingsCommandValidator().Validate(new RecordPingsCommand(Array.Empty<FieldPingInput>())).IsValid.Should().BeFalse();
        new RecordPingsCommandValidator().Validate(new RecordPingsCommand(new[] { new FieldPingInput(19, 200, null, null, 101) })).Errors.Should().HaveCount(2);
        var v = new GetFieldVisitsQueryValidator();
        v.Validate(new GetFieldVisitsQuery(new DateOnly(2027, 1, 1), new DateOnly(2027, 3, 31))).IsValid.Should().BeTrue();
        v.Validate(new GetFieldVisitsQuery(new DateOnly(2027, 1, 1), new DateOnly(2027, 4, 3))).IsValid.Should().BeFalse();
        v.Validate(new GetFieldVisitsQuery(new DateOnly(2027, 2, 1), new DateOnly(2027, 1, 1))).IsValid.Should().BeFalse();
    }

    private static Employee Person(int id, int companyId = 3, int? managerId = null, string first = "Asha")
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", companyId);
        Set(e, "ManagerId", managerId);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", "E" + id);
        return e;
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
        throw new InvalidOperationException(name);
    }
}
