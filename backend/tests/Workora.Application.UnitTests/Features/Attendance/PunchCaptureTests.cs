using System.Runtime.CompilerServices;
using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.Validators;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.Validators;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Attendance;

/// <summary>Location and selfie with web check-ins (FR-17.1).</summary>
public class PunchCaptureTests
{
    private const int Company = 4;

    // A branch in Bengaluru, and points about 50 m and 2 km from it.
    private const decimal BranchLat = 12.97160000m;
    private const decimal BranchLon = 77.59460000m;
    private const decimal NearLat = 12.97205000m;
    private const decimal FarLat = 12.98960000m;

    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1 };

    private readonly Mock<ICompanySettings> _settings = new();
    private readonly Mock<IFileStorageService> _storage = new();

    public PunchCaptureTests()
    {
        _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("attendance-selfies/k1.jpg");
    }

    private void Rules(bool location, bool selfie)
    {
        _settings.Setup(s => s.GetAsync(Company, CompanySettingCatalog.AttendanceLocation, It.IsAny<CancellationToken>())).ReturnsAsync(location ? 1m : 0m);
        _settings.Setup(s => s.GetAsync(Company, CompanySettingCatalog.AttendanceSelfie, It.IsAny<CancellationToken>())).ReturnsAsync(selfie ? 1m : 0m);
    }

    private PunchCaptureService Service() => new(_settings.Object, _storage.Object);

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private static Employee Employee(int? radius = 200, bool place = true)
    {
        var branch = Branch.Create(Company, "Bengaluru", "BLR", "Bengaluru");
        if (place) branch.SetGeofence(BranchLat, BranchLon, radius);
        var employee = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(employee, "CompanyId", Company);
        Set(employee, "Branch", branch);
        return employee;
    }

    private static UploadedFile File(byte[] bytes, string name = "me.jpg") => new(new MemoryStream(bytes), name, "image/jpeg", bytes.Length);

    [Fact]
    public void Distance_between_points_is_in_metres()
    {
        PunchGeo.DistanceMeters(BranchLat, BranchLon, NearLat, BranchLon).Should().BeInRange(48, 52);
        PunchGeo.DistanceMeters(BranchLat, BranchLon, FarLat, BranchLon).Should().BeInRange(1990, 2010);
        PunchGeo.DistanceMeters(BranchLat, BranchLon, BranchLat, BranchLon).Should().Be(0);
    }

    [Fact]
    public async Task Nothing_is_asked_when_the_company_has_both_off()
    {
        Rules(false, false);

        var (capture, error) = await Service().CaptureAsync(Employee(), null, null);

        error.Should().BeNull();
        capture.Should().Be(new PunchCapture(PunchMethod.Web));
        _storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Location_is_kept_with_the_distance_when_within_the_radius()
    {
        Rules(true, false);

        var (capture, error) = await Service().CaptureAsync(Employee(), new PunchLocation(NearLat, BranchLon, 20.4m), null);

        error.Should().BeNull();
        capture!.Latitude.Should().Be(NearLat);
        capture.AccuracyMeters.Should().Be(20);
        capture.DistanceMeters.Should().BeInRange(48, 52);
    }

    [Fact]
    public async Task Location_is_needed_when_the_company_records_it()
    {
        Rules(true, false);

        var (capture, error) = await Service().CaptureAsync(Employee(), null, null);

        capture.Should().BeNull();
        error.Should().Be(PunchCaptureMessages.LocationNeeded);
    }

    [Fact]
    public async Task A_check_in_beyond_the_radius_is_refused_with_the_distance()
    {
        Rules(true, false);

        var (capture, error) = await Service().CaptureAsync(Employee(), new PunchLocation(FarLat, BranchLon, 10m), null);

        capture.Should().BeNull();
        error.Should().Contain("Bengaluru").And.Contain("within 200 m");
    }

    [Fact]
    public async Task Accuracy_counts_up_to_a_limit()
    {
        Rules(true, false);

        // About 50 m away with a 30 m radius: let through by 25 m of accuracy, but not by 10 m.
        (await Service().CaptureAsync(Employee(30), new PunchLocation(NearLat, BranchLon, 25m), null)).Error.Should().BeNull();
        (await Service().CaptureAsync(Employee(30), new PunchLocation(NearLat, BranchLon, 10m), null)).Error.Should().NotBeNull();
    }

    [Fact]
    public async Task A_very_rough_location_is_refused()
    {
        Rules(true, false);

        var (_, error) = await Service().CaptureAsync(Employee(), new PunchLocation(NearLat, BranchLon, 1500m), null);

        error.Should().Contain("1500 m");
    }

    [Fact]
    public async Task Without_a_radius_or_a_place_any_location_is_taken()
    {
        Rules(true, false);

        var noRadius = await Service().CaptureAsync(Employee(radius: null), new PunchLocation(FarLat, BranchLon, 10m), null);
        noRadius.Error.Should().BeNull();
        noRadius.Capture!.DistanceMeters.Should().BeInRange(1990, 2010);

        var noPlace = await Service().CaptureAsync(Employee(place: false), new PunchLocation(FarLat, BranchLon, 10m), null);
        noPlace.Error.Should().BeNull();
        noPlace.Capture!.DistanceMeters.Should().BeNull();
    }

    [Fact]
    public async Task Selfie_is_needed_when_the_company_asks_and_stored_by_its_bytes()
    {
        Rules(false, true);

        (await Service().CaptureAsync(Employee(), null, null)).Error.Should().Be(PunchCaptureMessages.SelfieNeeded);

        var (capture, error) = await Service().CaptureAsync(Employee(), null, File(Jpeg));
        error.Should().BeNull();
        capture!.SelfieKey.Should().Be("attendance-selfies/k1.jpg");
        capture.SelfieType.Should().Be("image/jpeg");
    }

    [Fact]
    public async Task A_selfie_that_is_not_an_image_is_refused_and_not_stored()
    {
        Rules(false, true);

        var (_, error) = await Service().CaptureAsync(Employee(), null, File("not a photo"u8.ToArray()));

        error.Should().Be(PunchCaptureMessages.SelfieNotImage);
        _storage.Verify(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_refused_location_does_not_store_the_selfie()
    {
        Rules(true, true);

        await Service().CaptureAsync(Employee(), new PunchLocation(FarLat, BranchLon, 10m), File(Jpeg));

        _storage.Verify(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void A_correction_keeps_the_capture_of_a_time_it_leaves_and_replaces_one_it_changes()
    {
        var day = new DateOnly(2027, 3, 2);
        var checkIn = new DateTimeOffset(2027, 3, 2, 4, 0, 0, TimeSpan.Zero);
        var record = AttendanceRecord.Create(1, day, checkIn);
        record.CaptureCheckIn(new PunchCapture(PunchMethod.Web, NearLat, BranchLon, 10, 50, "k1", "image/jpeg"));

        record.ApplyCorrection(checkIn, checkIn.AddHours(9), AttendanceStatus.Present, 8m, PunchMethod.Device);

        record.CheckInMethod.Should().Be(PunchMethod.Web);
        record.CheckInSelfieKey.Should().Be("k1");
        record.CheckOutMethod.Should().Be(PunchMethod.Device);

        record.ApplyCorrection(checkIn.AddMinutes(-30), checkIn.AddHours(9), AttendanceStatus.Present);

        record.CheckInMethod.Should().Be(PunchMethod.Manual);
        record.CheckInLatitude.Should().BeNull();
        record.CheckInSelfieKey.Should().BeNull();
        record.CheckOutMethod.Should().Be(PunchMethod.Device);

        record.ApplyCorrection(null, checkIn.AddHours(9), AttendanceStatus.Present);
        record.CheckInMethod.Should().BeNull();
    }

    [Fact]
    public async Task A_branch_radius_needs_a_place()
    {
        var branch = Branch.Create(Company, "Pune", "PUN", "Pune");
        branch.SetGeofence(null, null, 300);
        branch.GeofenceRadiusMeters.Should().BeNull();

        branch.SetGeofence(18.52040000m, 73.85670000m, 300);
        branch.GeofenceRadiusMeters.Should().Be(300);

        var validator = new CreateBranchCommandValidator(new FakeEntityIdResolver());
        var company = FakeEntityIdResolver.Uuid(Company);
        (await validator.ValidateAsync(new CreateBranchCommand(company, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false, null, null, null, 300)))
            .Errors.Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.RadiusNeedsLocation);
        (await validator.ValidateAsync(new CreateBranchCommand(company, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false, null, 18.5m, 73.8m, 10)))
            .Errors.Should().Contain(e => e.ErrorMessage.StartsWith("The radius must be"));
        (await validator.ValidateAsync(new CreateBranchCommand(company, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false, null, 18.5m, null, null)))
            .Errors.Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.LocationIncomplete);
        (await validator.ValidateAsync(new CreateBranchCommand(company, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false, null, 18.5m, 73.8m, 300)))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void A_check_in_location_needs_both_coordinates_in_range()
    {
        var validator = new CheckInCommandValidator();

        validator.Validate(new CheckInCommand(null, PunchLocation.From(12m, null, null))).Errors
            .Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.LocationIncomplete);
        validator.Validate(new CheckInCommand(null, PunchLocation.From(95m, 77m, null))).Errors
            .Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.LatitudeInvalid);
        validator.Validate(new CheckInCommand(null, PunchLocation.From(12m, 77m, -1m))).Errors
            .Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.AccuracyInvalid);
        validator.Validate(new CheckInCommand(null, PunchLocation.From(12m, 77m, 15m))).IsValid.Should().BeTrue();
        PunchLocation.From(null, null, 15m).Should().BeNull();
    }

    [Fact]
    public void Only_HR_and_managers_see_colleagues_places_and_selfies()
    {
        var employee = new Mock<ICurrentUserService>();
        employee.Setup(u => u.HasPermission(It.IsAny<string>())).Returns(false);
        var manager = new Mock<ICurrentUserService>();
        manager.Setup(u => u.HasPermission(Workora.Shared.Constants.Authorization.PolicyNames.Attendance.Approve)).Returns(true);

        PunchPrivacy.SeesOthers(employee.Object).Should().BeFalse();
        PunchPrivacy.SeesOthers(manager.Object).Should().BeTrue();

        var row = new Workora.Application.Features.Attendance.DTOs.DailyAttendanceRowDto
        {
            CheckInMethod = PunchMethod.Web, CheckInLatitude = NearLat, CheckInLongitude = BranchLon, CheckInDistanceMeters = 50, HasCheckInSelfie = true
        };
        PunchPrivacy.Hide(row);
        row.CheckInMethod.Should().Be(PunchMethod.Web);
        row.CheckInLatitude.Should().BeNull();
        row.CheckInDistanceMeters.Should().BeNull();
        row.HasCheckInSelfie.Should().BeFalse();
    }

    [Fact]
    public void A_selfie_must_be_a_photo_file_of_at_most_5_mb()
    {
        var validator = new CheckOutCommandValidator();

        validator.Validate(new CheckOutCommand(null, null, File(Jpeg, "me.gif"))).Errors
            .Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.SelfieNotImage);
        validator.Validate(new CheckOutCommand(null, null, new UploadedFile(Stream.Null, "me.jpg", "image/jpeg", 6 * 1024 * 1024))).Errors
            .Should().Contain(e => e.ErrorMessage == PunchCaptureMessages.SelfieTooLarge);
        validator.Validate(new CheckOutCommand(null, null, File(Jpeg))).IsValid.Should().BeTrue();
    }
}
