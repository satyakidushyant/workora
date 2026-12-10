using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Commands;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Emails.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Emails;

public class EmailTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 6, 0, 0, TimeSpan.Zero);

    private static OutboundEmail Email(string to = "a@example.com") =>
        OutboundEmail.Queue(3, EmailKind.Notification, to, "A", "Acme", "hr@acme.test", "Hello", "<p>hi</p>", "hi", Now);

    [Fact]
    public void Wording_is_filled_and_escaped_so_it_cannot_add_markup()
    {
        var (text, html) = EmailTemplateCatalog.Body("Hi {{name}},\n{{link}}\n{{unknown}}end",
            new Dictionary<string, string> { ["name"] = "<b>A&B</b>", ["link"] = "https://x.test/a?b=1&c=2" }, "Acme & Co");

        text.Should().Be("Hi <b>A&B</b>,\nhttps://x.test/a?b=1&c=2\nend");
        html.Should().Contain("Hi &lt;b&gt;A&amp;B&lt;/b&gt;,<br>")
            .And.Contain("<a href=\"https://x.test/a?b=1&amp;c=2\"")
            .And.Contain("Acme &amp; Co")
            .And.NotContain("<b>A");
    }

    [Fact]
    public void A_subject_is_one_line_and_unknown_placeholders_are_found()
    {
        EmailTemplateCatalog.Subject("Hello\n  {{ title }} ", new Dictionary<string, string> { ["title"] = "X" }).Should().Be("Hello X");
        EmailTemplateCatalog.UnknownPlaceholders(EmailTemplateCatalog.Get(EmailKind.Notification), "{{name}} {{salary}} {{ salary }} {{title}} {{pan}}")
            .Should().Equal("salary", "pan");
        EmailTemplateCatalog.Editable.Select(d => d.Kind).Should().BeEquivalentTo(new[] { EmailKind.Notification, EmailKind.OfferLetter });
    }

    [Fact]
    public void A_failing_email_is_tried_again_later_and_given_up_after_five_tries()
    {
        var e = Email();
        e.MarkAttemptFailed("refused", Now);
        e.Should().Match<OutboundEmail>(x => x.IsPending && x.Attempts == 1 && x.NextAttemptAt == Now.AddMinutes(1) && x.LastError == "refused");
        e.MarkAttemptFailed("refused", Now);
        e.MarkAttemptFailed("refused", Now);
        e.MarkAttemptFailed("refused", Now);
        e.NextAttemptAt.Should().Be(Now.AddMinutes(60));
        e.MarkAttemptFailed(new string('x', 900), Now);

        e.Status.Should().Be(EmailStatus.Failed);
        e.LastError!.Length.Should().Be(EmailLimits.ErrorMaxLength);
        e.HtmlBody.Should().NotBeEmpty("a failed email keeps its body so it can be sent again");
        e.Retry(Now.AddDays(1)).Should().BeTrue();
        e.Should().Match<OutboundEmail>(x => x.IsPending && x.Attempts == 0 && x.NextAttemptAt == Now.AddDays(1));
    }

    [Fact]
    public void A_sent_email_loses_its_bodies_and_cannot_be_sent_again()
    {
        var e = Email();
        e.MarkSent(Now);

        e.Should().Match<OutboundEmail>(x => x.Status == EmailStatus.Sent && x.SentAt == Now && x.HtmlBody == "" && x.TextBody == "" && x.Attempts == 1);
        e.Retry(Now).Should().BeFalse();
    }

    [Fact]
    public async Task The_sender_saves_each_email_as_it_goes_and_deletes_old_ones()
    {
        var ok = Email("ok@example.com");
        var bad = Email("bad@example.com");
        var outbox = new Mock<IEmailOutboxRepository>();
        outbox.Setup(o => o.GetDueAsync(Now, EmailLimits.BatchSize, It.IsAny<CancellationToken>())).ReturnsAsync(new List<OutboundEmail> { ok, bad });
        outbox.Setup(o => o.PurgeAsync(Now.AddDays(-EmailLimits.KeepDays), It.IsAny<CancellationToken>())).ReturnsAsync(4);
        var transport = new Mock<IEmailTransport>();
        var sent = new List<EmailEnvelope>();
        transport.Setup(t => t.SendAsync(It.IsAny<EmailEnvelope>(), It.IsAny<CancellationToken>()))
            .Returns((EmailEnvelope e, CancellationToken _) =>
            {
                if (e.To == "bad@example.com") throw new InvalidOperationException("Mailbox unavailable");
                sent.Add(e);
                return Task.CompletedTask;
            });
        var unitOfWork = new Mock<IUnitOfWork>();
        var clock = new Mock<IDateTimeProvider>();
        clock.Setup(c => c.UtcNow).Returns(Now);

        var run = await new EmailDispatcher(outbox.Object, transport.Object, unitOfWork.Object, clock.Object, NullLogger<EmailDispatcher>.Instance,
                new Mock<ICompanyRepository>().Object, new Mock<ICompanyLogoStore>().Object)
            .SendDueAsync();

        run.Should().Be(new EmailRunDto(1, 1, 0, 4));
        sent.Should().ContainSingle().Which.Should().Match<EmailEnvelope>(e => e.FromName == "Acme" && e.ReplyTo == "hr@acme.test" && e.HtmlBody == "<p>hi</p>"
            && e.Kind == "Notification");
        ok.Status.Should().Be(EmailStatus.Sent);
        bad.Should().Match<OutboundEmail>(x => x.IsPending && x.Attempts == 1 && x.LastError == "Mailbox unavailable");
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private sealed class Outbox
    {
        public readonly Mock<IEmailOutboxRepository> Repo = new();
        public readonly Mock<IEmailTemplateRepository> Templates = new();
        public readonly Mock<ISystemSettingRepository> Settings = new();
        public readonly Mock<ICompanyRepository> Companies = new();
        public readonly List<OutboundEmail> Added = new();

        public Outbox()
        {
            var company = (Company)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Company));
            typeof(Company).GetProperty("Name")!.SetValue(company, "Acme Pvt Ltd");
            typeof(Company).GetProperty("Email")!.SetValue(company, "contact@acme.test");
            Companies.Setup(c => c.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(company);
            Repo.Setup(r => r.AddAsync(It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()))
                .Callback<OutboundEmail, CancellationToken>((e, _) => Added.Add(e)).ReturnsAsync((OutboundEmail e, CancellationToken _) => e);
        }

        public EmailOutbox Make()
        {
            var clock = new Mock<IDateTimeProvider>();
            clock.Setup(c => c.UtcNow).Returns(Now);
            return new EmailOutbox(Repo.Object, Templates.Object, Settings.Object, Companies.Object, clock.Object);
        }
    }

    [Fact]
    public async Task A_company_email_comes_from_its_name_with_its_contact_address_for_replies_unless_set()
    {
        var o = new Outbox();
        (await o.Make().SenderAsync(3)).Should().Be(new EmailSender("Acme Pvt Ltd", "contact@acme.test"));
        (await o.Make().SenderAsync(null)).Should().Be(new EmailSender("Workora", null));

        o.Settings.Setup(s => s.GetByKeyAsync(3, EmailLimits.FromNameKey, It.IsAny<CancellationToken>())).ReturnsAsync(SystemSetting.Create(3, EmailLimits.FromNameKey, "Acme HR"));
        o.Settings.Setup(s => s.GetByKeyAsync(3, EmailLimits.ReplyToKey, It.IsAny<CancellationToken>())).ReturnsAsync(SystemSetting.Create(3, EmailLimits.ReplyToKey, "hr@acme.test"));
        (await o.Make().SenderAsync(3)).Should().Be(new EmailSender("Acme HR", "hr@acme.test"));
    }

    [Fact]
    public async Task A_company_s_own_wording_is_used_for_its_emails()
    {
        var o = new Outbox();
        o.Templates.Setup(t => t.GetAsync(3, EmailKind.Notification, It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmailTemplate.Create(3, EmailKind.Notification, "[{{company}}] {{title}}", "Dear {{name}}: {{message}} {{link}}", Now));

        var email = await o.Make().QueueAsync(new EmailDraft(EmailKind.Notification, "asha@acme.test", "Asha", 3, new Dictionary<string, string>
        {
            ["name"] = "Asha", ["title"] = "Leave approved", ["message"] = "Enjoy.", ["link"] = "https://app.test/app/leave/my",
        }));

        o.Added.Should().ContainSingle();
        email.Should().Match<OutboundEmail>(e => e.Subject == "[Acme Pvt Ltd] Leave approved" && e.TextBody == "Dear Asha: Enjoy. https://app.test/app/leave/my"
            && e.FromName == "Acme Pvt Ltd" && e.ReplyTo == "contact@acme.test" && e.CompanyId == 3 && e.IsPending && e.QueuedAt == Now);
    }

    [Fact]
    public async Task A_password_reset_is_always_in_Workora_s_wording()
    {
        var o = new Outbox();
        var email = await o.Make().QueueAsync(new EmailDraft(EmailKind.PasswordReset, "a@b.test", null, null,
            new Dictionary<string, string> { ["link"] = "https://app.test/reset?t=1" }));

        email.Subject.Should().Be("Reset your Workora password");
        email.TextBody.Should().Contain("https://app.test/reset?t=1");
        email.FromName.Should().Be("Workora");
        o.Templates.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task An_offer_email_shows_the_expiry_day_in_India()
    {
        var outbox = new Mock<IEmailOutbox>();
        EmailDraft? draft = null;
        outbox.Setup(o => o.QueueAsync(It.IsAny<EmailDraft>(), It.IsAny<CancellationToken>())).Callback<EmailDraft, CancellationToken>((d, _) => draft = d)
            .ReturnsAsync((OutboundEmail)null!);
        var unitOfWork = new Mock<IUnitOfWork>();

        await new QueuedEmailService(outbox.Object, unitOfWork.Object)
            .SendOfferLetterEmailAsync(3, "ravi@x.test", "Ravi", "https://app.test/offer?token=t", new DateTimeOffset(2027, 1, 19, 20, 0, 0, TimeSpan.Zero));

        draft!.Should().Match<EmailDraft>(d => d.Kind == EmailKind.OfferLetter && d.CompanyId == 3 && d.Values["expiresOn"] == "20 Jan 2027"
            && d.Values["candidateName"] == "Ravi");
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Wording_may_use_only_known_placeholders_and_must_keep_a_link_where_one_is_needed()
    {
        var v = new UpdateEmailTemplateCommandValidator();
        v.Validate(new UpdateEmailTemplateCommand(EmailKind.OfferLetter, "Offer", "Dear {{candidateName}}, see {{link}}")).IsValid.Should().BeTrue();
        v.Validate(new UpdateEmailTemplateCommand(EmailKind.OfferLetter, "Offer", "Dear {{candidateName}}")).Errors.Select(e => e.ErrorMessage)
            .Should().Equal(EmailMessages.LinkRequired);
        v.Validate(new UpdateEmailTemplateCommand(EmailKind.Notification, "{{title}} {{salary}}", "{{message}}")).Errors.Select(e => e.ErrorMessage)
            .Should().Equal(string.Format(EmailMessages.UnknownPlaceholdersFormat, "{{salary}}"));
        v.Validate(new UpdateEmailTemplateCommand(EmailKind.PasswordReset, "x", "{{link}}")).Errors.Select(e => e.ErrorMessage)
            .Should().Contain(EmailMessages.TemplateNotEditable);
        v.Validate(new UpdateEmailTemplateCommand(EmailKind.Notification, "", new string('x', EmailLimits.TemplateBodyMaxLength + 1))).Errors
            .Select(e => e.ErrorMessage).Should().BeEquivalentTo(EmailMessages.SubjectRequired, EmailMessages.BodyTooLong);

        var s = new UpdateEmailSettingsCommandValidator();
        s.Validate(new UpdateEmailSettingsCommand("Acme HR", "hr@acme.test")).IsValid.Should().BeTrue();
        s.Validate(new UpdateEmailSettingsCommand(null, "")).IsValid.Should().BeTrue();
        s.Validate(new UpdateEmailSettingsCommand(null, "not-an-address")).Errors.Select(e => e.ErrorMessage).Should().Equal(EmailMessages.ReplyToInvalid);
    }
}
