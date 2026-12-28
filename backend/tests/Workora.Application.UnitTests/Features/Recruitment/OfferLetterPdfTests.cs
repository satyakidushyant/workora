using System.Text;
using FluentAssertions;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.UnitTests.Features.Companies;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Recruitment;

/// <summary>The offer letter PDF (FR-14.1) under the company's letterhead (FR-06.7).</summary>
public class OfferLetterPdfTests
{
    private static readonly DateTimeOffset Sent = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    private static readonly PayslipIssuer Issuer = new("Acme India", "1 MG Road, Pune", "hr@acme.test", null, null, "ABCDE1234F",
        "U72200MH2020PTC123456", "key", "INR", "PNEA12345B", "27ABCDE1234F1Z5");

    private static OfferLetterDto Letter(OfferStatus status = OfferStatus.Sent, string? notes = null, string name = "Asha Rao") =>
        new("Acme India", name, "Engineer", "Engineering", "Senior Engineer", 1_200_000m, "INR", new DateOnly(2027, 1, 4), "Pune",
            EmploymentType.FullTime, notes, status, status == OfferStatus.Draft ? null : Sent, status == OfferStatus.Draft ? null : Sent.AddDays(7),
            status is OfferStatus.Accepted ? Sent.AddDays(2) : null, status == OfferStatus.Sent);

    private static string Page(byte[] pdf, int index = 0) => CompanyLogoTests.Streams(pdf)[index].Text();

    [Fact]
    public void The_letter_carries_the_letterhead_and_the_terms()
    {
        var pdf = OfferLetterPdf.Build(Letter(), Issuer, CompanyLogo.From(TestImages.Png(200, 80)));
        var page = Page(pdf);
        foreach (var text in new[] { "(Acme India)", "(Offer of employment)", "(10 December 2026)", "(Dear Asha Rao,)", "(Senior Engineer)",
                     "(Rs. 12,00,000.00)", "(4 January 2027)", "(Full-time)", "PAN ABCDE1234F", "GSTIN 27ABCDE1234F1Z5", "(Yours sincerely,)",
                     "17 December 2026 using the link in your email" })
        {
            page.Should().Contain(text);
        }

        page.Should().Contain("/Im0 Do");
        OfferLetterPdf.FileName(Letter()).Should().Be("offer-letter-asha-rao.pdf");
        OfferLetterPdf.FileName(Letter(name: "??")).Should().Be("offer-letter-candidate.pdf");
    }

    [Theory]
    [InlineData(OfferStatus.Draft, "This is a draft and has not been sent")]
    [InlineData(OfferStatus.Accepted, "You accepted this offer on 12 December 2026")]
    [InlineData(OfferStatus.Withdrawn, "This offer has been withdrawn")]
    [InlineData(OfferStatus.Expired, "expired on 17 December 2026")]
    public void The_closing_says_where_the_offer_stands(OfferStatus status, string expected)
    {
        var page = Page(OfferLetterPdf.Build(Letter(status), Issuer));
        page.Should().Contain(expected);
        if (status == OfferStatus.Draft) page.Should().Contain("(Offer of employment \\(draft\\))").And.Contain("(Not sent yet)");
    }

    [Fact]
    public void Dates_are_indias_and_the_rupee_sign_is_spelled_out()
    {
        var letter = Letter(notes: "Bonus up to ₹50,000 or ₹ 60,000.") with { SentAt = new(2026, 12, 10, 20, 0, 0, TimeSpan.Zero) };
        var page = Page(OfferLetterPdf.Build(letter, Issuer));
        page.Should().Contain("(11 December 2026)").And.Contain("Bonus up to Rs. 50,000 or Rs. 60,000.");
        page.Should().NotContain("?");
    }

    [Fact]
    public void Long_notes_wrap_and_run_onto_a_second_page_without_cutting_words()
    {
        var paragraph = string.Join(" ", Enumerable.Repeat("This offer is subject to the usual background checks and to the documents you share.", 6));
        var notes = string.Join("\n\n", Enumerable.Repeat(paragraph, 8));
        var pdf = OfferLetterPdf.Build(Letter(notes: notes), Issuer);
        Encoding.Latin1.GetString(pdf).Should().Contain("/Count 2");
        Page(pdf).Should().NotContain("...");
        Page(pdf, 1).Should().Contain("(Yours sincerely,)");
    }
}
