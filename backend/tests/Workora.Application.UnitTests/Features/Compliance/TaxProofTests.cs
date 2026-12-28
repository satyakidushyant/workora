using FluentAssertions;
using Workora.Application.Features.Compliance.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Compliance;

public class TaxProofTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private static TaxDeclaration Declaration(TaxRegime regime = TaxRegime.Old, bool verified = true)
    {
        var d = TaxDeclaration.Create(1, 7, 2026, regime, 150000m, 25000m, 240000m, 0m, 10000m);
        if (verified) d.Review(true, 99, null);
        return d;
    }

    private static TaxDeclarationProof Add(TaxDeclaration d, TaxProofSection section, decimal amount) =>
        d.AddProof(section, amount, " LIC premium ", "key", "lic.pdf", ContentTypes.Pdf, 1000, Now);

    [Fact]
    public void Only_a_verified_declaration_with_proof_checking_open_can_be_reopened()
    {
        var d = TaxDeclaration.Create(1, 7, 2026, TaxRegime.New, 0m, 0m, 0m, 0m, 0m, null, 500_000m, 20_000m);
        d.Invoking(x => x.Reopen()).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxDeclarationNotVerified);

        d.Review(true, 3, null);
        d.CloseProofs(3, DateTimeOffset.UtcNow);
        d.Invoking(x => x.Reopen()).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxDeclarationReopenProofsFirst);

        d.ReopenProofs();
        d.Reopen();
        d.Status.Should().Be(TaxDeclarationStatus.Submitted);
        d.PreviousEmployerIncome.Should().Be(500_000m, "what it says keeps counting");
    }

    [Fact]
    public void A_proof_starts_pending_with_a_trimmed_description()
    {
        var p = Add(Declaration(), TaxProofSection.Section80C, 50000m);

        p.Status.Should().Be(TaxProofStatus.Pending);
        p.Description.Should().Be("LIC premium");
        p.CompanyId.Should().Be(1);
    }

    [Fact]
    public void Proofs_are_only_for_declared_sections_of_the_old_regime()
    {
        FluentActions.Invoking(() => Add(Declaration(TaxRegime.New), TaxProofSection.Section80C, 1m))
            .Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsOldRegimeOnly);
        FluentActions.Invoking(() => Add(Declaration(), TaxProofSection.HomeLoanInterest, 1m))
            .Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofSectionNotDeclared);
    }

    [Fact]
    public void A_declaration_holds_a_limited_number_of_proofs()
    {
        var d = Declaration();
        for (var i = 0; i < TaxDeclarationLimits.MaxProofs; i++) Add(d, TaxProofSection.Rent, 1000m);

        FluentActions.Invoking(() => Add(d, TaxProofSection.Rent, 1000m)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsFull);
    }

    [Fact]
    public void Only_a_pending_proof_can_be_taken_back()
    {
        var d = Declaration();
        var checkedOne = Add(d, TaxProofSection.Section80C, 1000m);
        var pending = Add(d, TaxProofSection.Section80C, 2000m);
        d.ReviewProof(checkedOne, true, 5, null, Now);

        FluentActions.Invoking(() => d.RemoveProof(checkedOne)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofAlreadyChecked);
        d.RemoveProof(pending);
        d.Proofs.Should().ContainSingle();
    }

    [Fact]
    public void Tax_follows_the_declared_amounts_until_proof_checking_is_closed_then_the_verified_proofs_up_to_the_declaration()
    {
        var d = Declaration();
        var lic = Add(d, TaxProofSection.Section80C, 50000m);
        var ppf = Add(d, TaxProofSection.Section80C, 150000m);
        var rent = Add(d, TaxProofSection.Rent, 120000m);
        d.ReviewProof(lic, true, 5, null, Now);
        d.ReviewProof(ppf, true, 5, null, Now);
        d.ReviewProof(rent, false, 5, "Unsigned receipt", Now);

        d.AllowedFor(TaxProofSection.Section80C).Should().Be(150000m);
        d.AllowedFor(TaxProofSection.Rent).Should().Be(240000m, "proof checking is still open");

        d.CloseProofs(5, Now);

        d.AllowedFor(TaxProofSection.Section80C).Should().Be(150000m, "never more than declared");
        d.AllowedFor(TaxProofSection.Rent).Should().Be(0m, "its only proof was rejected");
        d.AllowedFor(TaxProofSection.Section80D).Should().Be(0m, "nothing was proved");
        d.ProvenFor(TaxProofSection.Section80C).Should().Be(200000m);

        d.ReopenProofs();
        d.AllowedFor(TaxProofSection.Rent).Should().Be(240000m);
    }

    [Fact]
    public void Closing_needs_a_verified_declaration_and_every_proof_checked()
    {
        FluentActions.Invoking(() => Declaration(verified: false).CloseProofs(5, Now))
            .Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsCloseNeedsVerified);

        var d = Declaration();
        Add(d, TaxProofSection.Section80C, 1000m);
        FluentActions.Invoking(() => d.CloseProofs(5, Now)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsStillPending);
    }

    [Fact]
    public void Nothing_changes_once_proof_checking_is_closed()
    {
        var d = Declaration();
        var p = Add(d, TaxProofSection.Section80C, 1000m);
        d.ReviewProof(p, true, 5, null, Now);
        d.CloseProofs(5, Now);

        FluentActions.Invoking(() => Add(d, TaxProofSection.Section80C, 1m)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsClosed);
        FluentActions.Invoking(() => d.ReviewProof(p, false, 5, "x", Now)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsClosed);
        FluentActions.Invoking(() => d.RemoveProof(p)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsClosed);
        FluentActions.Invoking(() => d.CloseProofs(5, Now)).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsAlreadyClosed);
        FluentActions.Invoking(() => Declaration().ReopenProofs()).Should().Throw<DomainException>().WithMessage(ComplianceMessages.TaxProofsNotClosed);
    }

    [Fact]
    public void The_summary_shows_each_section()
    {
        var d = Declaration();
        var p = Add(d, TaxProofSection.Section80C, 60000m);
        Add(d, TaxProofSection.Section80C, 30000m);
        d.ReviewProof(p, true, 5, null, Now);

        var c80 = TaxProofRules.Summary(d).Single(s => s.Section == TaxProofSection.Section80C);
        c80.Should().Be((TaxProofSection.Section80C, 150000m, 60000m, 30000m, 150000m));
        TaxProofRules.Summary(d).Select(s => s.Section).Should().Equal(TaxProofSection.Section80C, TaxProofSection.Section80D,
            TaxProofSection.Rent, TaxProofSection.HomeLoanInterest, TaxProofSection.Other);
    }

    [Theory]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 }, ContentTypes.Pdf)]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, ContentTypes.Png)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, ContentTypes.Jpeg)]
    [InlineData(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, null)]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C }, null)]
    public void The_file_type_comes_from_its_bytes(byte[] head, string? expected) =>
        TaxProofRules.Sniff(head).Should().Be(expected);

    [Fact]
    public void Downloads_are_named_after_the_proof_and_section()
    {
        var p = Add(Declaration(), TaxProofSection.Section80D, 1m);
        TaxProofRules.DownloadName(p).Should().Be($"proof-{p.Uuid.ToString("N")[..8]}-section-80d.pdf");
    }
}
