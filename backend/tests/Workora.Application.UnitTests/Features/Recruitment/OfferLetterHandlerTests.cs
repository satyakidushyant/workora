using System.Reflection;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.Handlers;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Recruitment;

/// <summary>What the candidate's link shows and does (FR-14.1, FR-14.2).</summary>
public class OfferLetterHandlerTests
{
    private static readonly DateTimeOffset Sent = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly OfferLetterTerms Terms = new("Acme", "Asha Rao", "Developer", "Engineering", "Engineer", "Pune", EmploymentType.FullTime, "INR");

    private readonly Mock<IRecruitmentRepository> _recruitment = new();
    private readonly Mock<ITenantContextSetter> _scope = new();
    private readonly Mock<ITenantSnapshotProvider> _tenants = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly JobPosting _job = JobPosting.Create(1, 2, "Developer", "Build", "SQL", EmploymentType.FullTime, "Pune", 0, 5, 1, 2, 1, null);
    private readonly Candidate _candidate = Candidate.Create(1, 1, "Asha", "Rao", EmailAddress.Create("asha@example.com"), null, null, null, Sent);
    private readonly JobOffer _offer;

    public OfferLetterHandlerTests()
    {
        _candidate.Shortlist();
        _offer = _candidate.DraftOffer(9, 1_200_000m, new DateOnly(2027, 1, 4), null);
        Set(_offer, nameof(JobOffer.Candidate), _candidate);
        Set(_candidate, nameof(Candidate.JobPosting), _job);
        _candidate.SendOffer(_offer, "hash", Sent.AddDays(7), Sent, Terms);
        _recruitment.Setup(r => r.GetOfferByTokenHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync(_offer);
        At(Sent.AddDays(1));
    }

    private static void Set(object target, string property, object value) =>
        target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance)!.SetValue(target, value);

    private void At(DateTimeOffset now) => _clock.Setup(c => c.UtcNow).Returns(now);

    private OfferLetterHandlers Handler()
    {
        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.HashToken("raw")).Returns("hash");
        return new(_recruitment.Object, Mock.Of<ICompanyRepository>(), _scope.Object, tokens.Object, _clock.Object, Mock.Of<IUnitOfWork>(),
            Mock.Of<ICompanyLogoStore>(), _tenants.Object, _notifier.Object);
    }

    [Fact]
    public async Task A_sent_letter_keeps_its_terms_when_the_job_is_edited()
    {
        _job.Update(2, "Tester", "Test", "None", EmploymentType.Contract, "Mumbai", 0, 5, 1, 2, 1, null);
        var letter = (await Handler().Handle(new GetOfferLetterQuery("raw"), CancellationToken.None)).Data!;
        (letter.CompanyName, letter.JobTitle, letter.Location, letter.EmploymentType).Should().Be(("Acme", "Developer", "Pune", EmploymentType.FullTime));

        _offer.Resend("hash", Sent.AddDays(9), Sent.AddDays(2));
        _offer.Letter.Should().Be(Terms, "a new link carries the same letter");
    }

    [Fact]
    public async Task An_expired_link_shows_nothing_of_the_letter()
    {
        At(Sent.AddDays(7));
        var waiting = await Handler().Handle(new GetOfferLetterQuery("raw"), CancellationToken.None);
        waiting.IsSuccess.Should().BeFalse();
        waiting.Data.Should().BeNull();
        waiting.Message.Should().Be(RecruitmentMessages.OfferLinkExpired);

        _offer.Accept(Sent.AddDays(2));
        (await Handler().Handle(new GetOfferLetterQuery("raw"), CancellationToken.None)).Message.Should().Be(RecruitmentMessages.OfferLetterLinkExpired);
        (await Handler().Handle(new DownloadOfferLetterPdfQuery("raw"), CancellationToken.None)).Message.Should().Be(RecruitmentMessages.OfferLetterLinkExpired);
    }

    [Theory]
    [InlineData(true, "Asha Rao accepted the offer for Engineer")]
    [InlineData(false, "Asha Rao declined the offer for Engineer. Reason: Too far")]
    public async Task Those_who_make_offers_are_told_the_answer_inside_the_offers_own_organization(bool accept, string expected)
    {
        _tenants.Setup(t => t.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantInfo(5, Guid.NewGuid(), "ACME", "Acme", TenantStatus.Active, [new TenantCompanyInfo(1, Guid.NewGuid(), "ACME", "Acme", true)]));
        var scoped = false;
        _scope.Setup(s => s.SetTenant(It.Is<TenantContextSnapshot>(t => t.TenantId == 5 && t.AllowedCompanyIds.Single() == 1))).Callback(() => scoped = true);
        NotificationRecipients? to = null;
        NotificationContent? content = null;
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRecipients, NotificationContent, CancellationToken>((r, c, _) => { scoped.Should().BeTrue(); to = r; content = c; });

        (await Handler().Handle(new RespondToOfferCommand("raw", accept, accept ? null : "Too far"), CancellationToken.None)).IsSuccess.Should().BeTrue();

        (to!.Permission, to.CompanyId).Should().Be((PolicyNames.Recruitment.Offer, 1));
        content!.Message.Should().StartWith(expected);
        content.ActionUrl.Should().EndWith(_candidate.Uuid.ToString());
    }
}
