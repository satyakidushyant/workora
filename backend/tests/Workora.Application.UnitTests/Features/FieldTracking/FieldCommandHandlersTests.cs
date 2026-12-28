using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.FieldTracking;

public class FieldCommandHandlersTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 6, 0, 0, TimeSpan.Zero);
    private readonly Mock<IFieldVisitRepository> _visits = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<FieldVisit> _added = new();
    private readonly List<FieldGpsPing> _pings = new();
    private readonly Employee _me = Person(7, companyId: 3);

    public FieldCommandHandlersTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((_me, (string?)null));
        _visits.Setup(v => v.AddAsync(It.IsAny<FieldVisit>(), It.IsAny<CancellationToken>()))
            .Callback<FieldVisit, CancellationToken>((v, _) => _added.Add(v)).ReturnsAsync((FieldVisit v, CancellationToken _) => v);
        _visits.Setup(v => v.GetDetailAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _added.LastOrDefault());
        _visits.Setup(v => v.AddPingsAsync(It.IsAny<IEnumerable<FieldGpsPing>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<FieldGpsPing>, CancellationToken>((p, _) => _pings.AddRange(p)).Returns(Task.CompletedTask);
        _visits.Setup(v => v.GetVisitsAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FieldVisit>());
        _visits.Setup(v => v.GetPingsAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FieldGpsPing>());
    }

    private FieldCommandHandlers Handler() => new(_visits.Object, _self.Object, _unitOfWork.Object, _clock.Object, new FakeEntityIdResolver());

    [Fact]
    public async Task Check_in_is_always_for_the_signed_in_employee_and_their_company()
    {
        var result = await Handler().Handle(new CheckInCommand("Acme", "Demo", 19.07m, 72.87m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _added.Should().ContainSingle().Which.Should().Match<FieldVisit>(v => v.EmployeeId == 7 && v.CompanyId == 3 && v.CheckInTime == Now && v.IsOpen);
    }

    [Fact]
    public async Task Check_in_counts_the_km_from_the_day_s_locations()
    {
        var ping = FieldGpsPing.Create(3, 7, 19.0760m, 72.8777m, Now.AddMinutes(-20), 10, null);
        _visits.Setup(v => v.GetPingsAsync(3, null, 7, It.IsAny<DateTimeOffset>(), Now, It.IsAny<CancellationToken>())).ReturnsAsync(new List<FieldGpsPing> { ping });

        await Handler().Handle(new CheckInCommand("Acme", "Demo", 19.0860m, 72.8777m), CancellationToken.None);

        _added.Single().DistanceTraveledKm.Should().BeApproximately(1.11m, 0.02m);
    }

    [Fact]
    public async Task A_second_visit_is_refused_while_one_is_open()
    {
        var open = FieldVisit.CheckIn(3, 7, "Globex", "Demo", 19m, 72m, null, Now.AddHours(-1), 0);
        _visits.Setup(v => v.GetOpenVisitAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(open);

        var result = await Handler().Handle(new CheckInCommand("Acme", "Demo", 19m, 72m), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(string.Format(FieldTrackingMessages.VisitAlreadyOpenFormat, "Globex"));
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task Nobody_checks_out_someone_else_s_visit()
    {
        var theirs = FieldVisit.CheckIn(3, 8, "Acme", "Demo", 19m, 72m, null, Now.AddHours(-1), 0);
        _visits.Setup(v => v.GetDetailAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(theirs);

        var result = await Handler().Handle(new CheckOutCommand(FakeEntityIdResolver.Uuid(5), "done", null, null), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(FieldTrackingMessages.NotYourVisit);
        theirs.IsOpen.Should().BeTrue();
    }

    [Fact]
    public async Task Own_visit_checks_out_with_notes()
    {
        var mine = FieldVisit.CheckIn(3, 7, "Acme", "Demo", 19m, 72m, null, Now.AddHours(-1), 0);
        _visits.Setup(v => v.GetDetailAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(mine);

        var result = await Handler().Handle(new CheckOutCommand(FakeEntityIdResolver.Uuid(5), " Order placed ", 19.01m, 72.01m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mine.CheckOutTime.Should().Be(Now);
        mine.MeetingNotes.Should().Be("Order placed");
    }

    [Fact]
    public async Task Pings_too_old_or_ahead_of_time_are_skipped_and_the_rest_go_to_the_employee()
    {
        var result = await Handler().Handle(new RecordPingsCommand(new[]
        {
            new FieldPingInput(19m, 72m, null, 12m, 70),
            new FieldPingInput(19m, 72m, Now.AddHours(-2), null, null),
            new FieldPingInput(19m, 72m, Now.AddHours(-25), null, null),
            new FieldPingInput(19m, 72m, Now.AddMinutes(30), null, null),
            new FieldPingInput(19m, 72m, Now.AddMinutes(2), null, null),
        }), CancellationToken.None);

        result.Data.Should().Be(new FieldPingResultDto(3, 2));
        _pings.Should().OnlyContain(p => p.EmployeeId == 7 && p.CompanyId == 3 && p.RecordedAt <= Now);
        _pings[0].BatteryPercentage.Should().Be(70);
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
