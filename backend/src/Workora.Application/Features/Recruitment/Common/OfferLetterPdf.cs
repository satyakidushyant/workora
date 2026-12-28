using System.Globalization;
using System.Text.RegularExpressions;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Recruitment.Common;

/// <summary>The offer letter as a PDF under the issuing company's letterhead (FR-14.1, FR-06.7).</summary>
public static class OfferLetterPdf
{
    private const float Left = CompanyLetterhead.Left;
    private const float Right = CompanyLetterhead.Right;
    private const float Size = 10.5f;
    private const float Row = 15f;
    private const float Bottom = SimplePdf.PageHeight - 60f;
    private const float LabelWidth = 130f;

    // The letter goes to people in India: a letter sent at 1:30 am there is not dated the day before.
    private static readonly TimeSpan India = TimeSpan.FromHours(5.5);

    /// <summary>"offer-letter-asha-rao.pdf".</summary>
    public static string FileName(OfferLetterDto letter)
    {
        var slug = Regex.Replace(letter.CandidateName.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        return $"offer-letter-{(slug.Length == 0 ? "candidate" : slug)}.pdf";
    }

    /// <summary>"10 December 2026".</summary>
    public static string Date(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    private static string Date(DateTimeOffset? at) => 
        at.HasValue ? Date(DateOnly.FromDateTime(at.Value.ToOffset(India).DateTime)) : string.Empty;

    /// <summary>"full-time", "part-time", "contract", "internship".</summary>
    public static string Kind(EmploymentType type) => type switch
    {
        EmploymentType.FullTime => "full-time",
        EmploymentType.PartTime => "part-time",
        EmploymentType.Contract => "contract",
        EmploymentType.Intern => "internship",
        _ => type.ToString().ToLowerInvariant()
    };

    /// <summary>The closing line: what the reader should do, or where the offer stands.</summary>
    public static string Standing(OfferLetterDto letter) => letter.Status switch
    {
        OfferStatus.Draft => "This is a draft and has not been sent to the candidate.",
        OfferStatus.Sent => $"Please let us know your decision by {Date(letter.LinkExpiresAt)} using the link in your email.",
        OfferStatus.Accepted => $"You accepted this offer on {Date(letter.RespondedAt)}.",
        OfferStatus.Declined => $"You declined this offer on {Date(letter.RespondedAt)}.",
        OfferStatus.Withdrawn => "This offer has been withdrawn.",
        _ => $"The link to answer this offer expired on {Date(letter.LinkExpiresAt)}."
    };

    /// <summary>The file.</summary>
    public static byte[] Build(OfferLetterDto letter, PayslipIssuer issuer, CompanyLogo? logo = null)
    {
        var pdf = new SimplePdf();
        var draft = letter.Status == OfferStatus.Draft;
        var y = CompanyLetterhead.Draw(pdf, issuer, logo, draft ? "Offer of employment (draft)" : "Offer of employment",
            draft ? "Not sent yet" : Date(letter.SentAt));

        var position = letter.DesignationTitle ?? letter.JobTitle;
        y += 4;
        pdf.Text(Left, y, SimplePdf.Fit($"Dear {letter.CandidateName},", Right - Left, Size), Size);
        y += Row * 1.6f;
        y = Paragraph(pdf, y, $"We are pleased to offer you the position of {position} in our {letter.DepartmentName} team at {letter.Location}, " +
            $"on a {Kind(letter.EmploymentType)} basis. The main terms of the offer are:");

        y += 6;
        var terms = new (string Label, string Value, bool Bold)[]
        {
            ("Position", position, false),
            ("Department", letter.DepartmentName, false),
            ("Employment type", char.ToUpperInvariant(Kind(letter.EmploymentType)[0]) + Kind(letter.EmploymentType)[1..], false),
            ("Yearly salary", PayslipPdf.Money(letter.OfferedSalary, letter.Currency), true),
            ("Joining date", Date(letter.JoiningDate), false),
            ("Location", letter.Location, false)
        };
        pdf.Fill(Left, y - 12, Right - Left, terms.Length * Row + 10);
        foreach (var (label, value, bold) in terms)
        {
            pdf.Text(Left + 10, y, label, Size, gray: 0.4f);
            pdf.Text(Left + 10 + LabelWidth, y, SimplePdf.Fit(value, Right - Left - 20 - LabelWidth, Size, bold), Size, bold: bold);
            y += Row;
        }

        y += Row;
        if (!string.IsNullOrWhiteSpace(letter.Notes))
        {
            foreach (var part in letter.Notes.Replace("\r\n", "\n").Split('\n'))
            {
                y = string.IsNullOrWhiteSpace(part) ? y + Row / 2 : Paragraph(pdf, y, part.Trim());
            }

            y += Row / 2;
        }

        y = Paragraph(pdf, y, Standing(letter));
        y = Room(pdf, y + Row, Row * 3);
        pdf.Text(Left, y, "Yours sincerely,", Size);
        pdf.Text(Left, y + Row, SimplePdf.Fit(letter.CompanyName, Right - Left, Size, true), Size, bold: true);
        return pdf.ToBytes($"Offer letter - {letter.CandidateName}");
    }

    /// <summary>Writes <paramref name="text"/> wrapped to the page width, starting a new page when needed.</summary>
    private static float Paragraph(SimplePdf pdf, float y, string text)
    {
        foreach (var line in CompanyLetterhead.WrapWords(text, Right - Left, Size))
        {
            y = Room(pdf, y, Row);
            pdf.Text(Left, y, SimplePdf.Fit(line, Right - Left, Size), Size);
            y += Row;
        }

        return y + Row / 2;
    }

    private static float Room(SimplePdf pdf, float y, float needed)
    {
        if (y + needed <= Bottom) return y;
        pdf.NewPage();
        return 60f;
    }
}
