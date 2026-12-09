using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.AttendanceDevices.Common;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Validators;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.AttendanceDevices;

public class AttendanceDeviceTests
{
    private const int Company = 3;
    private const int Asha = 10;
    private const string Zone = "Asia/Kolkata";
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly DateOnly Day = new(2027, 3, 2);
    private static readonly DateTimeOffset Now = new(2027, 3, 2, 20, 0, 0, Ist);

    private readonly Mock<IAttendanceDeviceRepository> _devices = new();
    private readonly Mock<IAttendanceRepository> _attendance = new();
    private readonly Mock<IShiftRepository> _shifts = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<AttendancePunch> _saved = new();
    private AttendanceRecord? _added;

    public AttendanceDeviceTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now.ToUniversalTime());
        _devices.Setup(d => d.EmployeesByCodeAsync(Company, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, Employee> { ["E1"] = Employee(new DateOnly(2026, 1, 1)) });
        _devices.Setup(d => d.ExistingPunchesAsync(Company, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<(string, DateTimeOffset)>());
        _devices.Setup(d => d.AppliedPunchTimesAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DateTimeOffset>());
        _devices.Setup(d => d.AddPunchesAsync(It.IsAny<IEnumerable<AttendancePunch>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<AttendancePunch>, CancellationToken>((p, _) => _saved.AddRange(p)).Returns(Task.CompletedTask);
        _attendance.Setup(a => a.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AttendanceRecord, CancellationToken>((r, _) => _added = r).ReturnsAsync((AttendanceRecord r, CancellationToken _) => r);
        ShiftOn(Day, General());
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

    private static T Blank<T>() => (T)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static Employee Employee(DateOnly hired, DateOnly? left = null)
    {
        var branch = Blank<Branch>();
        Set(branch, "Timezone", Zone);
        var employee = Blank<Employee>();
        Set(employee, "Id", Asha);
        Set(employee, "CompanyId", Company);
        Set(employee, "EmployeeCode", "E1");
        Set(employee, "FirstName", "Asha");
        Set(employee, "LastName", "Rao");
        Set(employee, "HireDate", hired);
        Set(employee, "TerminationDate", left);
        Set(employee, "Branch", branch);
        return employee;
    }

    private static Shift General() => Shift.Create(Company, "General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0), false, 15, 60);

    private static Shift Night() => Shift.Create(Company, "Night", "NGT", new TimeOnly(22, 0), new TimeOnly(6, 0), true, 15, 60);

    private void ShiftOn(DateOnly day, Shift? shift)
    {
        EmployeeShiftAssignment? assignment = null;
        if (shift != null)
        {
            assignment = EmployeeShiftAssignment.Create(Asha, 1, day.AddDays(-30));
            Set(shift, "Id", 1);
            Set(assignment, "Shift", shift);
        }

        _shifts.Setup(s => s.GetActiveAssignmentAsync(Asha, day, It.IsAny<CancellationToken>())).ReturnsAsync(assignment);
    }

    private static DateTimeOffset At(int hour, int minute, int dayOffset = 0) =>
        new DateTimeOffset(Day.Year, Day.Month, Day.Day, hour, minute, 0, Ist).AddDays(dayOffset);

    private Task<PunchBatchResultDto> Process(params (string Code, DateTimeOffset At)[] punches) =>
        new PunchProcessor(_devices.Object, _attendance.Object, _shifts.Object, _unitOfWork.Object, _clock.Object)
            .ProcessAsync(Company, 7, PunchSource.Device, punches.Select(p => new DevicePunchDto(p.Code, p.At)).ToList());

    #region Keys

    [Fact]
    public void A_new_key_has_its_lookup_part_and_matches_only_its_own_hash()
    {
        var (key, prefix, hash) = DeviceKeys.Issue();
        var (other, _, _) = DeviceKeys.Issue();

        key.Should().StartWith("wkd_" + prefix + "_");
        prefix.Should().HaveLength(8);
        hash.Should().HaveLength(64);
        DeviceKeys.PrefixOf(key).Should().Be(prefix);
        DeviceKeys.Matches(key, hash).Should().BeTrue();
        DeviceKeys.Matches(other, hash).Should().BeFalse();
        DeviceKeys.Matches(key + "x", hash).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("wkd_abc")]
    [InlineData("wkd_ABCDEFGH_secret")]
    [InlineData("wkd_abcdefgh")]
    [InlineData("wkd_abcdefghXsecret")]
    public void A_malformed_key_has_no_lookup_part(string? key) => DeviceKeys.PrefixOf(key).Should().BeNull();

    #endregion

    #region Shift timing

    [Theory]
    [InlineData(9, 10, 18, 0, 0, 0)]
    [InlineData(9, 20, 18, 0, 20, 0)]
    [InlineData(8, 50, 17, 30, 0, 30)]
    [InlineData(9, 0, 18, 30, 0, 0)]
    public void Late_and_early_exit_count_against_the_shift_on_the_branch_clock(int inH, int inM, int outH, int outM, int late, int early)
    {
        var timing = ShiftTiming.For(Day, At(inH, inM).ToUniversalTime(), At(outH, outM).ToUniversalTime(), General(), Zone);
        timing.Should().Be((late, early));
    }

    [Fact]
    public void A_night_shift_counts_into_the_next_morning() =>
        ShiftTiming.For(Day, At(22, 30), At(5, 0, 1), Night(), Zone).Should().Be((30, 60));

    [Fact]
    public void Without_a_shift_nothing_is_late() => ShiftTiming.For(Day, At(11, 0), At(13, 0), null, Zone).Should().Be((0, 0));

    #endregion

    #region Punches

    [Fact]
    public async Task First_and_last_punch_become_check_in_and_check_out()
    {
        var result = await Process(("E1", At(9, 20)), ("E1", At(13, 0)), ("E1", At(18, 10)), ("E1", At(18, 10)));

        result.Should().Be(new PunchBatchResultDto(4, 3, 1, 0, 0, 0, 1));
        _added.Should().NotBeNull();
        _added!.AttendanceDate.Should().Be(Day);
        _added.CheckInTime.Should().Be(At(9, 20));
        _added.CheckOutTime.Should().Be(At(18, 10));
        _added.Status.Should().Be(AttendanceStatus.Late);
        _added.LateMinutes.Should().Be(20);
        _added.EarlyExitMinutes.Should().Be(0);
        _added.WorkingHours.Should().Be(8.83m);
        _saved.Should().HaveCount(3).And.OnlyContain(p => p.Outcome == PunchOutcome.Applied && p.AttendanceDate == Day && p.DeviceId == 7);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Unknown_codes_old_punches_and_repeats_are_kept_but_not_applied()
    {
        _devices.Setup(d => d.ExistingPunchesAsync(Company, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<(string, DateTimeOffset)> { ("E1", At(9, 0).ToUniversalTime()) });

        var result = await Process(("E1", At(9, 0)), ("ZZ9", At(9, 5)), ("E1", At(9, 0, -40)), ("E1", At(9, 0, 1)));

        result.Should().Be(new PunchBatchResultDto(4, 0, 1, 1, 0, 2, 0));
        _saved.Select(p => p.Outcome).Should().BeEquivalentTo(new[] { PunchOutcome.UnknownEmployee, PunchOutcome.OutOfRange, PunchOutcome.OutOfRange });
        _saved.Single(p => p.Outcome == PunchOutcome.UnknownEmployee).EmployeeId.Should().BeNull();
        _added.Should().BeNull();
    }

    [Fact]
    public async Task A_punch_before_joining_is_not_counted()
    {
        _devices.Setup(d => d.EmployeesByCodeAsync(Company, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, Employee> { ["E1"] = Employee(Day.AddDays(1)) });

        var result = await Process(("E1", At(9, 0)));

        result.NotEmployed.Should().Be(1);
        _saved.Single().Outcome.Should().Be(PunchOutcome.NotEmployed);
        _added.Should().BeNull();
    }

    [Fact]
    public async Task An_earlier_web_check_in_stays_and_punches_add_the_check_out()
    {
        var record = AttendanceRecord.Create(Asha, Day, At(9, 5), null, AttendanceStatus.Present);
        _attendance.Setup(a => a.GetByDateAsync(Asha, Day, It.IsAny<CancellationToken>())).ReturnsAsync(record);

        await Process(("E1", At(9, 30)), ("E1", At(17, 45)));

        record.CheckInTime.Should().Be(At(9, 5));
        record.CheckOutTime.Should().Be(At(17, 45));
        record.Status.Should().Be(AttendanceStatus.Present);
        record.EarlyExitMinutes.Should().Be(15);
        _attendance.Verify(a => a.Update(record), Times.Once);
        _added.Should().BeNull();
    }

    [Fact]
    public async Task A_day_on_leave_keeps_its_status()
    {
        var record = AttendanceRecord.Create(Asha, Day, null, null, AttendanceStatus.OnLeave);
        _attendance.Setup(a => a.GetByDateAsync(Asha, Day, It.IsAny<CancellationToken>())).ReturnsAsync(record);

        await Process(("E1", At(10, 0)), ("E1", At(12, 0)));

        record.Status.Should().Be(AttendanceStatus.OnLeave);
        record.CheckInTime.Should().Be(At(10, 0));
        record.CheckOutTime.Should().Be(At(12, 0));
    }

    [Fact]
    public async Task A_single_punch_is_a_check_in_only()
    {
        await Process(("E1", At(9, 0)));

        _added!.CheckInTime.Should().Be(At(9, 0));
        _added.CheckOutTime.Should().BeNull();
        _added.Status.Should().Be(AttendanceStatus.Present);
    }

    [Fact]
    public async Task An_early_morning_punch_after_a_night_shift_belongs_to_the_night_before()
    {
        var tomorrow = Day.AddDays(1);
        ShiftOn(Day, Night());
        ShiftOn(tomorrow, Night());
        _clock.Setup(c => c.UtcNow).Returns(At(12, 0, 1).ToUniversalTime());

        var result = await Process(("E1", At(22, 0)), ("E1", At(6, 5, 1)));

        result.DaysUpdated.Should().Be(1);
        _added!.AttendanceDate.Should().Be(Day);
        _added.CheckInTime.Should().Be(At(22, 0));
        _added.CheckOutTime.Should().Be(At(6, 5, 1));
        _added.EarlyExitMinutes.Should().Be(0);
    }

    [Fact]
    public void A_batch_needs_codes_and_at_most_a_thousand_punches()
    {
        var validator = new ReceiveDevicePunchesCommandValidator();
        validator.Validate(new ReceiveDevicePunchesCommand("k", new List<DevicePunchDto>())).IsValid.Should().BeFalse();
        validator.Validate(new ReceiveDevicePunchesCommand("k", new List<DevicePunchDto> { new(" ", Now) })).IsValid.Should().BeFalse();
        validator.Validate(new ReceiveDevicePunchesCommand("k", Enumerable.Range(0, 1001).Select(i => new DevicePunchDto("E1", Now)).ToList()))
            .IsValid.Should().BeFalse();
        validator.Validate(new ReceiveDevicePunchesCommand("k", new List<DevicePunchDto> { new("E1", Now) })).IsValid.Should().BeTrue();
    }

    #endregion

    #region Gate

    private readonly Mock<ITenantContextSetter> _scope = new();
    private readonly Mock<ITenantSnapshotProvider> _tenants = new();

    private (AttendanceDevice Device, string Key) Device(bool active = true)
    {
        var (key, prefix, hash) = DeviceKeys.Issue();
        var device = AttendanceDevice.Create(Company, null, "Main gate", null, prefix, hash, Now);
        device.AssignTenant(5);
        device.SetActive(active);
        _devices.Setup(d => d.GetByKeyPrefixAsync(prefix, It.IsAny<CancellationToken>())).ReturnsAsync(device);
        return (device, key);
    }

    private void Tenant(bool attendance = true, bool companyActive = true, TenantStatus status = TenantStatus.Active) =>
        _tenants.Setup(t => t.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(
            new TenantInfo(5, Guid.NewGuid(), "ACME", "Acme", status, new[] { new TenantCompanyInfo(Company, Guid.NewGuid(), "AC", "Acme India", companyActive) })
            {
                Modules = attendance ? new[] { ModuleCodes.Attendance } : Array.Empty<string>()
            });

    private Task<(AttendanceDevice? Device, string? CompanyName, string? Error)> Open(string? key) =>
        new DeviceGate(_devices.Object, _scope.Object, _tenants.Object, _clock.Object, NullLogger<DeviceGate>.Instance).OpenAsync(key);

    [Fact]
    public async Task A_device_with_a_good_key_is_scoped_to_its_company()
    {
        var (device, key) = Device();
        Tenant();

        var (opened, company, error) = await Open(key);

        error.Should().BeNull();
        opened.Should().BeSameAs(device);
        company.Should().Be("Acme India");
        _scope.Verify(s => s.SetSystem(), Times.Once);
        _scope.Verify(s => s.SetTenant(It.Is<TenantContextSnapshot>(t => t.TenantId == 5 && t.CompanyId == Company
            && t.AllowedCompanyIds.SequenceEqual(new[] { Company }))), Times.Once);
    }

    [Fact]
    public async Task Missing_malformed_and_wrong_keys_are_refused()
    {
        var (_, key) = Device();
        Tenant();

        (await Open(null)).Error.Should().Be(AttendanceDeviceMessages.KeyMissing);
        (await Open("not-a-key")).Error.Should().Be(AttendanceDeviceMessages.KeyInvalid);
        (await Open(key + "x")).Error.Should().Be(AttendanceDeviceMessages.KeyInvalid);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    [Fact]
    public async Task A_device_that_is_off_is_refused()
    {
        var (_, key) = Device(active: false);
        Tenant();

        (await Open(key)).Error.Should().Be(AttendanceDeviceMessages.DeviceOff);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    [Theory]
    [InlineData(false, true, TenantStatus.Active)]
    [InlineData(true, false, TenantStatus.Active)]
    [InlineData(true, true, TenantStatus.Suspended)]
    [InlineData(true, true, TenantStatus.Expired)]
    public async Task An_organization_that_cannot_take_punches_is_refused(bool attendance, bool companyActive, TenantStatus status)
    {
        var (_, key) = Device();
        Tenant(attendance, companyActive, status);

        (await Open(key)).Error.Should().Be(AttendanceDeviceMessages.OrganizationUnavailable);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    #endregion
}
