using System.Text;
using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Handlers;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Application.Features.FieldTracking.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.FieldTracking;

public class FieldFileTests
{
    // 11:30 India time.
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 6, 0, 0, TimeSpan.Zero);
    private static readonly byte[] Png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.Concat(new byte[200]).ToArray();
    private static readonly byte[] Jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }.Concat(new byte[200]).ToArray();
    private static readonly byte[] Webp = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ").Concat(new byte[200]).ToArray();
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n").Concat(new byte[200]).ToArray();

    private readonly Mock<IFieldVisitRepository> _visits = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<IFieldActorResolver> _actors = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IFileStorageService> _storage = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<string> _uploaded = new();
    private readonly Employee _me = Person(7);
    private readonly FieldVisit _visit;

    public FieldFileTests()
    {
        _visit = Visit(5, _me, Now.AddHours(-1));
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((_me, (string?)null));
        _actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new FieldActor(7, false, false));
        _tenant.Setup(t => t.CanViewSensitiveData).Returns(true);
        _visits.Setup(v => v.GetDetailAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(() => _visit);
        _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream _, string name, string module, CancellationToken _) =>
            {
                var key = $"{module}/{_uploaded.Count + 1}-{name}";
                _uploaded.Add(key);
                return key;
            });
    }

    private FieldFileHandlers Handler() => new(_visits.Object, _self.Object, _actors.Object, _tenant.Object, _storage.Object, _unitOfWork.Object, _clock.Object, new FakeEntityIdResolver());

    private static UploadedFile File(byte[] bytes, string name) => new(new MemoryStream(bytes), name, "application/octet-stream", bytes.Length);

    private Task<Workora.Shared.Responses.ApiResponse<FieldVisitDto>> Sign(string who = "R. Mehta", byte[]? bytes = null, string name = "sig.png") =>
        Handler().Handle(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Signature, File(bytes ?? Png, name), who), CancellationToken.None);

    private Task<Workora.Shared.Responses.ApiResponse<FieldVisitDto>> Photo(byte[]? bytes = null, string name = "a.jpg") =>
        Handler().Handle(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Photo, File(bytes ?? Jpeg, name), null, 19.07m, 72.87m), CancellationToken.None);

    [Fact]
    public void The_type_is_told_from_the_bytes()
    {
        FieldFileRules.Sniff(Png).Should().Be(ContentTypes.Png);
        FieldFileRules.Sniff(Jpeg).Should().Be(ContentTypes.Jpeg);
        FieldFileRules.Sniff(Webp).Should().Be(ContentTypes.Webp);
        FieldFileRules.Sniff(Pdf).Should().BeNull();
        FieldFileRules.Sniff(new byte[] { 0xFF }).Should().BeNull();
    }

    [Fact]
    public async Task The_client_signs_the_own_open_visit()
    {
        var result = await Sign("  R. Mehta ");

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be(FieldTrackingMessages.SignatureSaved);
        _uploaded.Should().ContainSingle().Which.Should().StartWith(FieldLimits.StorageModule + "/").And.EndWith("signature.png");
        var file = result.Data!.Files.Should().ContainSingle().Subject;
        file.Should().Match<FieldVisitFileDto>(f =>
            f.Kind == FieldVisitFileKind.Signature && f.SignedBy == "R. Mehta" && f.ContentType == ContentTypes.Png && f.TakenAt == Now && f.SizeBytes == Png.Length);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_new_signature_takes_the_place_of_the_old_one()
    {
        await Sign("First");
        var result = await Sign("Second");

        result.Data!.Files.Should().ContainSingle().Which.SignedBy.Should().Be("Second");
        _visit.Files.Should().ContainSingle();
    }

    [Fact]
    public async Task Up_to_five_photos_and_no_more()
    {
        for (var i = 0; i < FieldLimits.MaxPhotos; i++) (await Photo()).IsSuccess.Should().BeTrue();

        var result = await Photo();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(FieldTrackingMessages.PhotosFull);
        _uploaded.Should().HaveCount(FieldLimits.MaxPhotos);
    }

    [Fact]
    public async Task Photos_keep_where_they_were_taken_and_come_after_the_signature()
    {
        await Photo(Webp, "b.webp");
        var result = await Sign();

        result.Data!.Files.Select(f => f.Kind).Should().Equal(FieldVisitFileKind.Signature, FieldVisitFileKind.Photo);
        result.Data.Files[1].Should().Match<FieldVisitFileDto>(f =>
            f.ContentType == ContentTypes.Webp && f.Latitude == 19.07m && f.Longitude == 72.87m && f.SignedBy == null);
    }

    [Fact]
    public async Task A_file_that_is_not_the_image_it_claims_is_not_stored()
    {
        var photo = await Photo(Pdf, "scan.jpg");
        var signature = await Sign(bytes: Jpeg);

        photo.Message.Should().Be(FieldTrackingMessages.PhotoNotImage);
        signature.Message.Should().Be(FieldTrackingMessages.SignatureNotPng);
        _uploaded.Should().BeEmpty();
        _visit.Files.Should().BeEmpty();
    }

    [Fact]
    public async Task Nobody_adds_to_someone_else_s_visit()
    {
        var theirs = Visit(6, Person(8), Now.AddHours(-1));
        _visits.Setup(v => v.GetDetailAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(theirs);

        var result = await Handler().Handle(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(6), FieldVisitFileKind.Photo, File(Jpeg, "a.jpg")), CancellationToken.None);

        result.Message.Should().Be(FieldTrackingMessages.NotYourVisitFiles);
        _uploaded.Should().BeEmpty();
    }

    [Fact]
    public async Task After_check_out_they_change_until_the_end_of_that_day_only()
    {
        _visit.CheckOut(null, null, null, Now.AddHours(-0.5));
        (await Photo()).IsSuccess.Should().BeTrue();

        // Checked out at 23:30 India time the day before.
        var yesterday = Visit(6, _me, Now.AddHours(-13));
        yesterday.CheckOut(null, null, null, Now.AddHours(-12));
        _visits.Setup(v => v.GetDetailAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(yesterday);
        var result = await Handler().Handle(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(6), FieldVisitFileKind.Photo, File(Jpeg, "a.jpg")), CancellationToken.None);

        result.Message.Should().Be(FieldTrackingMessages.FilesClosed);
    }

    [Fact]
    public async Task A_photo_is_removed_from_the_visit()
    {
        await Photo();
        await Photo();
        Set(_visit.Files.First(), "Id", 41);
        Set(_visit.Files.First(), "Uuid", FakeEntityIdResolver.Uuid(41));
        Set(_visit.Files.Last(), "Id", 42);
        Set(_visit.Files.Last(), "Uuid", FakeEntityIdResolver.Uuid(42));

        var result = await Handler().Handle(new DeleteFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(41)), CancellationToken.None);
        var missing = await Handler().Handle(new DeleteFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(99)), CancellationToken.None);

        result.Message.Should().Be(FieldTrackingMessages.FileRemoved);
        result.Data!.Files.Should().ContainSingle().Which.Id.Should().Be(FakeEntityIdResolver.Uuid(42));
        missing.Message.Should().Be(FieldTrackingMessages.FileNotFound);
    }

    [Fact]
    public async Task The_file_opens_for_who_may_see_the_visit()
    {
        await Sign();
        Set(_visit.Files.Single(), "Id", 41);
        Set(_visit.Files.Single(), "Uuid", FakeEntityIdResolver.Uuid(41));
        _storage.Setup(s => s.OpenReadAsync(_uploaded[0], It.IsAny<CancellationToken>())).ReturnsAsync(new MemoryStream(Png));

        var mine = await Handler().Handle(new GetFieldVisitFileQuery(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(41)), CancellationToken.None);
        mine.Data!.Should().Match<FieldVisitFileContent>(f => f.FileName == $"visit-{_me.EmployeeCode}-{FieldDay.DateOf(_visit.CheckInTime):yyyy-MM-dd}-signature.png" && f.ContentType == ContentTypes.Png);

        _actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new FieldActor(9, false, true));
        (await Handler().Handle(new GetFieldVisitFileQuery(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(41)), CancellationToken.None)).Message.Should().Be(FieldTrackingMessages.VisitNotFound);

        Set(_me, "ManagerId", 9);
        (await Handler().Handle(new GetFieldVisitFileQuery(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(41)), CancellationToken.None)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Support_mode_without_sensitive_access_cannot_open_them()
    {
        _tenant.Setup(t => t.CanViewSensitiveData).Returns(false);

        var act = () => Handler().Handle(new GetFieldVisitFileQuery(FakeEntityIdResolver.Uuid(5), FakeEntityIdResolver.Uuid(41)), CancellationToken.None);

        await act.Should().ThrowAsync<TenantAccessException>();
    }

    [Fact]
    public void The_validator_wants_a_signer_and_the_right_type_and_size()
    {
        var v = new AddFieldVisitFileCommandValidator();
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Signature, File(Png, "s.png"), " ")).Errors
            .Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.SignedByRequired);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Signature, File(Png, "s.jpg"), "R")).Errors
            .Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.SignatureNotPng);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Signature, new UploadedFile(Stream.Null, "s.png", "", FieldLimits.SignatureMaxBytes + 1), "R"))
            .Errors.Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.SignatureTooLarge);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Photo, new UploadedFile(Stream.Null, "a.JPG", "", FieldLimits.PhotoMaxBytes)))
            .IsValid.Should().BeTrue();
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Photo, File(Pdf, "a.pdf"))).Errors
            .Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.PhotoNotImage);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Photo, null)).Errors
            .Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.FileRequired);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), (FieldVisitFileKind)9, File(Jpeg, "a.jpg"))).Errors
            .Select(e => e.ErrorMessage).Should().Contain(FieldTrackingMessages.FileKindInvalid);
        v.Validate(new AddFieldVisitFileCommand(FakeEntityIdResolver.Uuid(5), FieldVisitFileKind.Photo, File(Jpeg, "a.jpg"), null, 19m)).Errors
            .Select(e => e.ErrorMessage).Should().Equal(FieldTrackingMessages.LocationIncomplete);
    }

    private static FieldVisit Visit(int id, Employee employee, DateTimeOffset checkIn)
    {
        var visit = FieldVisit.CheckIn(3, employee.Id, "Acme", "Demo", 19m, 72m, null, checkIn, 0);
        Set(visit, "Id", id);
        Set(visit, "Employee", employee);
        return visit;
    }

    private static Employee Person(int id, int? managerId = null)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", 3);
        Set(e, "ManagerId", managerId);
        Set(e, "FirstName", "Asha");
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
