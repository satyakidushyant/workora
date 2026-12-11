using FluentAssertions;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Application.Features.QrPoints.Validators;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.QrPoints;

/// <summary>Input checks of QR points and QR scans, with the field names the client sees.</summary>
public class QrPointValidatorTests
{
    [Fact]
    public void A_point_needs_a_name_of_two_to_a_hundred_characters()
    {
        var validator = new CreateQrPointCommandValidator();

        validator.Validate(new CreateQrPointCommand("", null)).Errors.Should().ContainSingle(e => e.PropertyName == "Name" && e.ErrorMessage == QrPointMessages.NameRequired);
        validator.Validate(new CreateQrPointCommand(" A ", null)).Errors.Should().ContainSingle(e => e.PropertyName == "Name");
        validator.Validate(new CreateQrPointCommand(new string('a', 101), null)).Errors.Should().ContainSingle(e => e.PropertyName == "Name");
        validator.Validate(new CreateQrPointCommand("Main gate", Guid.Empty)).Errors.Should().ContainSingle(e => e.PropertyName == "BranchId");
        validator.Validate(new CreateQrPointCommand("Main gate", Guid.NewGuid())).IsValid.Should().BeTrue();
        new UpdateQrPointCommandValidator().Validate(new UpdateQrPointCommand(Guid.NewGuid(), "x", null)).Errors.Should().ContainSingle(e => e.PropertyName == "Name");
    }

    [Fact]
    public void A_scan_needs_a_code_and_a_sound_location_and_selfie()
    {
        var validator = new QrPunchCommandValidator();

        validator.Validate(new QrPunchCommand("")).Errors.Should().ContainSingle(e => e.PropertyName == "Code" && e.ErrorMessage == QrPointMessages.CodeRequired);
        validator.Validate(new QrPunchCommand(new string('a', 101))).Errors.Should().ContainSingle(e => e.PropertyName == "Code");
        validator.Validate(new QrPunchCommand("c", new PunchLocation(95m, 10m, 5m))).Errors.Should().ContainSingle(e => e.PropertyName == "Location.Latitude");
        validator.Validate(new QrPunchCommand("c", null, new UploadedFile(new MemoryStream(), "me.gif", "image/gif", 10))).Errors
            .Should().ContainSingle(e => e.PropertyName == "Selfie.Selfie");
        validator.Validate(new QrPunchCommand("c", new PunchLocation(18.5m, 73.8m, 10m))).IsValid.Should().BeTrue();
    }
}
