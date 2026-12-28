using FluentAssertions;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.Commands;
using Workora.Application.Features.Documents.Common;
using Workora.Application.Features.Documents.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Documents;

public class DocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 4);

    // HR is employee 3; employee 10 owns the documents; employee 11 is someone else; a manager holds documents.view only.
    private static DocumentActor Hr => new(3, "Hana K", true, true);
    private static DocumentActor Owner => new(10, "Asha K", true, false);
    private static DocumentActor Other => new(11, "Ravi K", true, false);

    private static Document EmployeeDoc(bool verified = false, DateOnly? expiry = null) =>
        Document.Create(1, 10, " PAN card ", DocumentCategory.Pan, null, expiry, false, "k1", "pan.pdf", "application/pdf", 1000, "Asha K", verified, Now);

    private static Document CompanyDoc(bool shared) =>
        Document.Create(1, null, "Holiday list", DocumentCategory.Other, null, null, shared, "k2", "holidays.pdf", "application/pdf", 1000, "Hana K", true, Now);

    [Fact]
    public void Document_checks_its_details()
    {
        var d = EmployeeDoc();
        d.Title.Should().Be("PAN card");
        d.Status.Should().Be(DocumentStatus.Submitted);
        d.Invoking(x => x.Update(" ", DocumentCategory.Pan, null, null, false, false)).Should().Throw<DomainException>();
        d.Invoking(x => x.Update("PAN", DocumentCategory.Pan, Today, Today.AddDays(-1), false, false)).Should().Throw<DomainException>();
        d.Invoking(x => x.Update("PAN", DocumentCategory.Pan, null, null, true, false)).Should().Throw<DomainException>("only company documents are shared");
        d.Invoking(x => x.Update("PAN", (DocumentCategory)99, null, null, false, false)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Employee_uploads_wait_for_hr_and_changes_go_back_for_a_check()
    {
        var d = EmployeeDoc();
        d.Invoking(x => x.Reject(" ", "Hana K", Now)).Should().Throw<DomainException>();
        d.Reject("Blurred", "Hana K", Now);
        d.Status.Should().Be(DocumentStatus.Rejected);
        d.RejectReason.Should().Be("Blurred");
        d.Invoking(x => x.Reject("Again", "Hana K", Now)).Should().Throw<DomainException>("only handed-in documents are sent back");

        d.ReplaceFile("k3", "pan2.pdf", "application/pdf", 900, "Asha K", false, Now);
        d.Status.Should().Be(DocumentStatus.Submitted);
        d.RejectReason.Should().BeNull();
        d.Verify("Hana K", Now);
        d.Status.Should().Be(DocumentStatus.Verified);
        d.Invoking(x => x.Verify("Hana K", Now)).Should().Throw<DomainException>();

        d.Update("PAN", DocumentCategory.Pan, null, null, false, byEmployee: false);
        d.Status.Should().Be(DocumentStatus.Verified, "HR's change keeps the check");
        d.Update("PAN card", DocumentCategory.Pan, null, null, false, byEmployee: true);
        d.Status.Should().Be(DocumentStatus.Submitted);
    }

    [Fact]
    public void Expiry_is_counted_in_days()
    {
        EmployeeDoc().DaysToExpiry(Today).Should().BeNull();
        EmployeeDoc(expiry: Today.AddDays(30)).DaysToExpiry(Today).Should().Be(30);
        EmployeeDoc(expiry: Today.AddDays(-2)).DaysToExpiry(Today).Should().Be(-2);
    }

    [Fact]
    public void Who_sees_what()
    {
        var own = EmployeeDoc();
        Hr.CanSee(own).Should().BeTrue();
        Owner.CanSee(own).Should().BeTrue();
        Other.CanSee(own).Should().BeFalse("identity papers are private");
        Other.CanSee(CompanyDoc(shared: true)).Should().BeTrue();
        Other.CanSee(CompanyDoc(shared: false)).Should().BeFalse();
        new DocumentActor(11, "Ravi K", false, false).CanSee(CompanyDoc(shared: true)).Should().BeFalse("documents.view is needed");

        Owner.CanUploadFor(10).Should().BeTrue();
        Owner.CanUploadFor(11).Should().BeFalse();
        Owner.CanUploadFor(null).Should().BeFalse();
        Hr.CanUploadFor(null).Should().BeTrue();
        Hr.UploadsVerified(10).Should().BeTrue();
        Hr.UploadsVerified(3).Should().BeFalse("nobody checks their own document");
        Owner.UploadsVerified(10).Should().BeFalse();
    }

    [Fact]
    public void Actions_follow_the_status()
    {
        var d = EmployeeDoc();
        Owner.Actions(d).Edit.Should().BeTrue();
        Owner.Actions(d).Delete.Should().BeTrue();
        Owner.Actions(d).Verify.Should().BeFalse();
        Hr.Actions(d).Verify.Should().BeTrue();
        Hr.Actions(d).Reject.Should().BeTrue();

        d.Verify("Hana K", Now);
        Owner.Actions(d).Edit.Should().BeFalse("verified documents are HR's");
        Owner.Actions(d).Delete.Should().BeFalse();
        Hr.Actions(d).Verify.Should().BeFalse();
        Hr.Actions(d).Edit.Should().BeTrue();

        var hrOwn = Document.Create(1, 3, "PAN", DocumentCategory.Pan, null, null, false, "k", "p.pdf", "application/pdf", 1, "Hana K", false, Now);
        Hr.Actions(hrOwn).Verify.Should().BeFalse();
        Hr.Actions(CompanyDoc(true)).Verify.Should().BeFalse("company documents need no check");
    }

    [Fact]
    public void Validators_check_requests()
    {
        var file = new UploadedFile(new MemoryStream(new byte[10]), "pan.pdf", "application/pdf", 10);
        var upload = new UploadDocumentCommandValidator();
        var ok = new UploadDocumentCommand(FakeEntityIdResolver.Uuid(10), "PAN", DocumentCategory.Pan, null, null, false, file);
        upload.Validate(ok).IsValid.Should().BeTrue();
        upload.Validate(ok with { File = null }).IsValid.Should().BeFalse();
        upload.Validate(ok with { File = file with { FileName = "pan.exe" } }).IsValid.Should().BeFalse();
        upload.Validate(ok with { File = file with { Length = 11 * 1024 * 1024 } }).IsValid.Should().BeFalse();
        upload.Validate(ok with { IsShared = true }).IsValid.Should().BeFalse();
        upload.Validate(ok with { EmployeeId = null, IsShared = true }).IsValid.Should().BeTrue();
        upload.Validate(ok with { IssueDate = Today, ExpiryDate = Today.AddDays(-1) }).IsValid.Should().BeFalse();

        new ReviewDocumentCommandValidator().Validate(new ReviewDocumentCommand(FakeEntityIdResolver.Uuid(1), false, " ")).IsValid.Should().BeFalse();
        new ReviewDocumentCommandValidator().Validate(new ReviewDocumentCommand(FakeEntityIdResolver.Uuid(1), true)).IsValid.Should().BeTrue();
    }
}
