using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.Mappings;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Application.Features.QrPoints.Common;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Application.Features.QrPoints.Handlers;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;
using Xunit;

namespace Workora.Application.UnitTests.Features.QrPoints;

/// <summary>Checking in and out by scanning a QR point's code (FR-17.6).</summary>
public class QrPunchCommandHandlerTests
{
    private const int Company = 3;
    private const int OtherCompany = 9;
    private const int Asha = 10;
    private const int Pune = 4;
    private const int Mumbai = 5;
    private const int PointId = 7;
    private const string Zone = "Asia/Kolkata";
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly DateOnly Day = new(2027, 3, 2);
    private static readonly byte[] Key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();

    private readonly Mock<IQrPointRepository> _points = new();
    private readonly Mock<IQrCodeKeys> _keys = new();
    private readonly Mock<IAttendanceRepository> _attendance = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IShiftRepository> _shifts = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IPunchCaptureService> _capture = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<AttendanceMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private readonly Employee _employee;
    private readonly QrPoint _point;
    private DateTimeOffset _now = At(9, 5);
    private AttendanceRecord? _added;

    public QrPunchCommandHandlerTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(() => _now.ToUniversalTime());
        var userUuid = Guid.NewGuid();
        _currentUser.Setup(c => c.UserId).Returns(userUuid);
        var user = User.Create(EmailAddress.Create("asha@acme.test"), "Asha", "Rao", "hash");
        Set(user, "Id", 21);
        _users.Setup(u => u.GetByUuidAsync(userUuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _employee = Employee(new DateOnly(2026, 1, 1));
        _employees.Setup(e => e.GetByUserIdAsync(21, It.IsAny<CancellationToken>())).ReturnsAsync(_employee);

        _point = QrPoint.Create(Company, null, "Main gate", "abcdefgh", new string('0', 64), _now);
        Set(_point, "Id", PointId);
        _points.Setup(p => p.GetWithBranchAsync(_point.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(_point);
        _keys.Setup(k => k.KeyFor(_point.Uuid, It.IsAny<int>())).Returns((Guid _, int version) => Key.Select(b => (byte)(b + version)).ToArray());

        _capture.Setup(c => c.CaptureAsync(It.IsAny<Employee>(), It.IsAny<PunchLocation?>(), It.IsAny<UploadedFile?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new PunchCapture(PunchMethod.Web, 18.52m, 73.85m, 12, 40, "attendance-selfies/s.jpg", "image/jpeg"), (string?)null));
        _attendance.Setup(a => a.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AttendanceRecord, CancellationToken>((r, _) => _added = r).ReturnsAsync((AttendanceRecord r, CancellationToken _) => r);
        ShiftOn(Day, Shift.Create(Company, "General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0), false, 15, 60));
    }

    #region Helpers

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

    private static Branch Branch(int id, string name)
    {
        var branch = Domain.Entities.Branch.Create(Company, name, name[..3].ToUpperInvariant(), name);
        Set(branch, "Id", id);
        Set(branch, "Timezone", Zone);
        return branch;
    }

    private static Employee Employee(DateOnly hired)
    {
        var employee = Blank<Employee>();
        Set(employee, "Id", Asha);
        Set(employee, "CompanyId", Company);
        Set(employee, "EmployeeCode", "E1");
        Set(employee, "FirstName", "Asha");
        Set(employee, "LastName", "Rao");
        Set(employee, "HireDate", hired);
        Set(employee, "BranchId", Pune);
        Set(employee, "Branch", Branch(Pune, "Pune"));
        return employee;
    }

    private void ShiftOn(DateOnly day, Shift? shift)
    {
        EmployeeShiftAssignment? assignment = null;
        if (shift != null)
        {
            Set(shift, "Id", 1);
            assignment = EmployeeShiftAssignment.Create(Asha, 1, day.AddDays(-30));
            Set(assignment, "Shift", shift);
        }

        _shifts.Setup(s => s.GetActiveAssignmentAsync(Asha, day, It.IsAny<CancellationToken>())).ReturnsAsync(assignment);
    }

    private static DateTimeOffset At(int hour, int minute, int dayOffset = 0) =>
        new DateTimeOffset(Day.Year, Day.Month, Day.Day, hour, minute, 0, Ist).AddDays(dayOffset);

    private void Today(AttendanceRecord? record) =>
        _attendance.Setup(a => a.GetByDateAsync(Asha, Day, It.IsAny<CancellationToken>())).ReturnsAsync(record);

    private string Code(long windowOffset = 0, int? keyVersion = null) =>
        QrCodes.Make(_point.Uuid, QrCodes.WindowOf(_now) + windowOffset, Key.Select(b => (byte)(b + (keyVersion ?? _point.KeyVersion))).ToArray());

    private Task<ApiResponse<QrPunchResultDto>> Scan(string? code = null) =>
        new QrPunchCommandHandler(_points.Object, _keys.Object, _attendance.Object, _employees.Object, _users.Object, _shifts.Object,
            _currentUser.Object, _capture.Object, _unitOfWork.Object, _mapper, _clock.Object).Handle(new QrPunchCommand(code ?? Code()), default);

    private void NothingSaved()
    {
        _added.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion

    #region Check-in and check-out

    [Fact]
    public async Task The_first_scan_of_the_day_checks_in_by_qr_at_the_point()
    {
        var result = await Scan();

        result.IsSuccess.Should().BeTrue(result.Message);
        result.Message.Should().Be(AttendanceMessages.CheckedIn);
        result.Data!.Action.Should().Be("checkIn");
        result.Data.PointName.Should().Be("Main gate");
        _added.Should().NotBeNull();
        _added!.AttendanceDate.Should().Be(Day);
        _added.CheckInTime.Should().Be(_now.ToUniversalTime());
        _added.Status.Should().Be(AttendanceStatus.Present);
        _added.CheckInMethod.Should().Be(PunchMethod.Qr);
        _added.CheckInQrPointId.Should().Be(PointId);
        _added.CheckInSelfieKey.Should().Be("attendance-selfies/s.jpg");
        _added.CheckInDistanceMeters.Should().Be(40);
        result.Data.Record.CheckInMethod.Should().Be(PunchMethod.Qr);
        result.Data.Record.CheckInQrPointId.Should().Be(PointId);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Lateness_is_judged_as_for_a_web_check_in()
    {
        _now = At(9, 40);

        await Scan();

        _added!.Status.Should().Be(AttendanceStatus.Late);
        _added.LateMinutes.Should().Be(40);
    }

    [Fact]
    public async Task A_later_scan_checks_out_with_worked_hours_and_early_exit()
    {
        var record = AttendanceRecord.Create(Asha, Day, At(9, 0));
        record.CaptureCheckIn(new PunchCapture(PunchMethod.Qr, QrPointId: PointId));
        Today(record);
        _now = At(17, 30);

        var result = await Scan();

        result.IsSuccess.Should().BeTrue(result.Message);
        result.Data!.Action.Should().Be("checkOut");
        record.CheckOutTime.Should().Be(_now.ToUniversalTime());
        record.WorkingHours.Should().Be(8.5m);
        record.OvertimeHours.Should().Be(0.5m);
        record.CheckOutMethod.Should().Be(PunchMethod.Qr);
        record.CheckOutQrPointId.Should().Be(PointId);
        result.Data.Record.CheckOutMethod.Should().Be(PunchMethod.Qr);
        _attendance.Verify(a => a.Update(record), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_morning_scan_checks_out_a_night_shift_begun_the_day_before()
    {
        var night = Shift.Create(Company, "Night", "NGT", new TimeOnly(22, 0), new TimeOnly(6, 0), true, 15, 60);
        var yesterday = AttendanceRecord.Create(Asha, Day.AddDays(-1), At(22, 0, -1));
        Set(yesterday, "Shift", night);
        _attendance.Setup(a => a.GetByDateAsync(Asha, Day.AddDays(-1), It.IsAny<CancellationToken>())).ReturnsAsync(yesterday);
        _now = At(6, 5);

        var result = await Scan();

        result.Data!.Action.Should().Be("checkOut");
        yesterday.CheckOutTime.Should().Be(_now.ToUniversalTime());
        yesterday.CheckOutMethod.Should().Be(PunchMethod.Qr);
        _added.Should().BeNull();
    }

    [Fact]
    public async Task After_check_out_the_day_is_closed()
    {
        Today(AttendanceRecord.Create(Asha, Day, At(9, 0), At(13, 0)));
        _now = At(18, 0);

        var result = await Scan();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(QrPointMessages.AlreadyCheckedInAndOut);
        NothingSaved();
    }

    [Fact]
    public async Task A_scan_within_the_gap_of_a_check_in_changes_nothing_and_says_when()
    {
        Today(AttendanceRecord.Create(Asha, Day, At(9, 2)));
        _now = At(9, 2).AddMinutes(QrPointLimits.MinPunchGapMinutes).AddSeconds(-1);

        var result = await Scan();

        result.IsSuccess.Should().BeTrue();
        result.Data!.Action.Should().Be("none");
        result.Message.Should().Be("Already checked in at 09:02.");
        result.Data.Record.CheckOutTime.Should().BeNull();
        NothingSaved();
        _capture.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_scan_within_the_gap_of_a_check_out_changes_nothing()
    {
        Today(AttendanceRecord.Create(Asha, Day, At(9, 0), At(18, 1)));
        _now = At(18, 2);

        var result = await Scan();

        result.IsSuccess.Should().BeTrue();
        result.Data!.Action.Should().Be("none");
        result.Message.Should().Be("Already checked out at 18:01.");
        NothingSaved();
    }

    [Fact]
    public async Task A_scan_once_the_gap_has_passed_checks_out()
    {
        Today(AttendanceRecord.Create(Asha, Day, At(9, 2)));
        _now = At(9, 2).AddMinutes(QrPointLimits.MinPunchGapMinutes);

        (await Scan()).Data!.Action.Should().Be("checkOut");
    }

    [Fact]
    public async Task Before_the_joining_date_the_scan_is_refused()
    {
        Set(_employee, "HireDate", Day.AddDays(1));

        var result = await Scan();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(string.Format(AttendanceMessages.YouCanCheckInFromYourFormat, Day.AddDays(1)));
        NothingSaved();
    }

    #endregion

    #region Refusals

    [Fact]
    public async Task A_point_of_another_company_is_refused()
    {
        Set(_point, "CompanyId", OtherCompany);

        var result = await Scan();

        result.Message.Should().Be(QrPointMessages.OtherCompany);
        NothingSaved();
    }

    [Fact]
    public async Task A_point_not_found_in_the_organization_reads_as_another_company()
    {
        var result = await Scan(QrCodes.Make(Guid.NewGuid(), QrCodes.WindowOf(_now), Key));

        result.Message.Should().Be(QrPointMessages.OtherCompany);
        NothingSaved();
    }

    [Fact]
    public async Task An_inactive_point_is_refused()
    {
        _point.SetActive(false);

        var result = await Scan();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(QrPointMessages.ScanPointOff);
        NothingSaved();
    }

    [Fact]
    public async Task A_point_of_another_branch_is_refused_with_the_branch_name()
    {
        _point.Update(Mumbai, "Main gate");
        Set(_point, "Branch", Branch(Mumbai, "Mumbai"));

        var result = await Scan();

        result.Message.Should().Be("This code is for the Mumbai branch.");
        NothingSaved();
    }

    [Fact]
    public async Task A_point_of_the_employees_own_branch_is_taken()
    {
        _point.Update(Pune, "Main gate");
        Set(_point, "Branch", Branch(Pune, "Pune"));

        (await Scan()).IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(-10)]
    [InlineData(1)]
    public async Task A_code_outside_its_window_is_expired(long windowOffset)
    {
        var result = await Scan(Code(windowOffset));

        result.Message.Should().Be(QrPointMessages.CodeExpired);
        NothingSaved();
    }

    [Fact]
    public async Task The_code_shown_just_before_is_still_taken()
    {
        (await Scan(Code(-1))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task A_tampered_or_garbled_code_is_refused()
    {
        var parts = Code().Split('.');

        (await Scan($"{parts[0]}.{parts[1]}.{new string('A', 22)}")).Message.Should().Be(QrPointMessages.CodeExpired);
        (await Scan("https://example.test/not-a-code")).Message.Should().Be(QrPointMessages.CodeExpired);
        NothingSaved();
    }

    [Fact]
    public async Task A_code_from_before_a_new_link_is_refused()
    {
        var old = Code();
        _point.RenewLink("hgfedcba", new string('1', 64), _now);

        (await Scan(old)).Message.Should().Be(QrPointMessages.CodeExpired);
        (await Scan(Code())).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task When_the_location_or_selfie_is_refused_nothing_is_recorded()
    {
        _capture.Setup(c => c.CaptureAsync(It.IsAny<Employee>(), It.IsAny<PunchLocation?>(), It.IsAny<UploadedFile?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((PunchCapture?)null, PunchCaptureMessages.SelfieNeeded));

        var result = await Scan();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(PunchCaptureMessages.SelfieNeeded);
        NothingSaved();
    }

    [Fact]
    public async Task A_refused_code_never_takes_the_location_or_selfie()
    {
        await Scan(Code(-5));
        Set(_point, "CompanyId", OtherCompany);
        await Scan();

        _capture.VerifyNoOtherCalls();
    }

    #endregion
}
