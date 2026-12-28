using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Handlers;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Companies;

/// <summary>
/// The company logo (FR-06.2): only PNG or JPEG pictures a PDF can draw are accepted; payslip PDFs and pages and emails
/// carry it with the company's registrations (FR-06.7).
/// </summary>
public class CompanyLogoTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Png_and_jpeg_pictures_are_read_and_others_refused()
    {
        PdfImage.Load(TestImages.Png(5, 4))!.Should().Match<PdfImage>(i => i.Width == 5 && i.Height == 4);
        PdfImage.Load(TestImages.Png(6, 2, alpha: true))!.Width.Should().Be(6);
        PdfImage.Load(TestImages.Jpeg(300, 120))!.Should().Match<PdfImage>(i => i.Width == 300 && i.Height == 120);

        PdfImage.Load(TestImages.Png(5, 4, interlaced: true)).Should().BeNull("interlaced PNGs are not supported");
        PdfImage.Load(TestImages.Jpeg(30, 30, components: 4)).Should().BeNull("CMYK JPEGs are not supported");
        PdfImage.Load(TestImages.Jpeg(2001, 2001)).Should().BeNull("more than 2000 x 2000 pixels");
        PdfImage.Load(Encoding.ASCII.GetBytes("GIF89a....")).Should().BeNull();
        PdfImage.Load(TestImages.Png(5, 4)[..40]).Should().BeNull("a cut-off file");
    }

    [Fact]
    public void A_png_is_decoded_pixel_for_pixel_with_its_transparency_as_a_mask()
    {
        var pdf = new SimplePdf();
        pdf.Image(PdfImage.Load(TestImages.Png(4, 2, alpha: true))!, 40, 40, 40, 20);
        var raw = Encoding.Latin1.GetString(pdf.ToBytes("t"));
        raw.Should().Contain("/XObject << /Im0 8 0 R >>").And.Contain("/SMask 9 0 R").And.Contain("/Subtype /Image /Width 4 /Height 2");

        var streams = Streams(pdf.ToBytes("t"));
        // Page content, then RGB, then alpha.
        streams[0].Text().Should().Contain("/Im0 Do");
        streams[1].Should().Equal(255, 0, 0, 215, 0, 40, 175, 0, 80, 135, 0, 120, 255, 30, 0, 215, 30, 40, 175, 30, 80, 135, 30, 120);
        streams[2].Should().Equal(255, 255, 128, 128, 255, 255, 128, 128);
    }

    [Fact]
    public void An_opaque_picture_has_no_mask_and_fits_its_box()
    {
        var image = PdfImage.Load(TestImages.Png(200, 100))!;
        var pdf = new SimplePdf();
        pdf.Image(image, 0, 0, 10, 10);
        Encoding.Latin1.GetString(pdf.ToBytes("t")).Should().NotContain("/SMask");
        var (w, h) = SimplePdf.FitImage(image, 110, 52);
        w.Should().BeApproximately(104f, 0.01f);
        h.Should().BeApproximately(52f, 0.01f);
        SimplePdf.FitImage(PdfImage.Load(TestImages.Png(20, 10))!, 110, 52).Should().Be((20f, 10f), "a small logo is not enlarged");
    }

    [Fact]
    public void The_payslip_pdf_draws_the_logo_beside_the_company()
    {
        var run = new PayslipArchiveRun(42, FakeEntityIdResolver.Uuid(42), 1, 2026, 11, PayrollStatus.Approved, PayrollRunType.Regular, null,
            new PayslipIssuer("Acme", null, null, null, null, "ABCDE1234F", null, "key", "INR", Gstin: "27ABCDE1234F1Z5"));
        var slip = new PayslipArchiveSlip("E001", "Asha Rao", null, null, null, null, null, 100m, 0m, 100m, PaymentStatus.Pending, null,
            Array.Empty<PayslipArchiveLine>());
        var logo = CompanyLogo.From(TestImages.Jpeg(220, 104))!;

        var withLogo = Streams(PayslipPdf.Build(run, slip, logo));
        withLogo[0].Text().Should().Contain("/Im0 Do").And.Contain("(PAN ABCDE1234F)").And.Contain("(GSTIN 27ABCDE1234F1Z5)");
        Streams(PayslipPdf.Build(run, slip))[0].Text().Should().NotContain("Do Q");
    }

    [Fact]
    public void Every_registration_fits_beside_the_logo_wrapping_at_the_separators()
    {
        var run = new PayslipArchiveRun(42, FakeEntityIdResolver.Uuid(42), 1, 2026, 11, PayrollStatus.Approved, PayrollRunType.Regular, null,
            new PayslipIssuer("Acme India Private Limited", "1 MG Road, Shivajinagar, Pune 411005", "hr@acme.test", "+91 20 4000 1000", "https://acme.test",
                "ABCDE1234F", "U72200MH2020PTC123456", "key", "INR", "PNEA12345B", "27ABCDE1234F1Z5", "MHPUN0012345000", "12345678901234567"));
        var slip = new PayslipArchiveSlip("E001", "Asha Rao", null, null, null, null, null, 100m, 0m, 100m, PaymentStatus.Pending, null,
            Array.Empty<PayslipArchiveLine>());
        var page = Streams(PayslipPdf.Build(run, slip, CompanyLogo.From(TestImages.Png(300, 140))))[0].Text();
        foreach (var id in new[] { "CIN U72200MH2020PTC123456", "PAN ABCDE1234F", "TAN PNEA12345B", "GSTIN 27ABCDE1234F1Z5", "PF code MHPUN0012345000",
                     "ESIC code 12345678901234567" })
        {
            page.Should().Contain(id);
        }

        page.Should().NotContain("...", "no registration is cut off");
        PayslipPdf.Wrap("aaaa · bbbb · cccc", SimplePdf.Width("aaaa · bbbb", 9), 9).Should().Equal("aaaa · bbbb", "cccc");
    }

    // ---------- Upload ----------

    private readonly Mock<ICompanyRepository> _companies = new();
    private readonly Mock<IFileStorageService> _storage = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Company _company = Company.Create("Acme", "ACME");

    private CompanyLogoHandlers Handlers()
    {
        typeof(Company).GetProperty("Id")!.SetValue(_company, 1);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(1);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 1 });
        _companies.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(_company);
        _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), CompanyLimits.LogoStorageModule, It.IsAny<CancellationToken>()))
            .ReturnsAsync("company-logos/new.png");
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CompanyDto>(It.IsAny<Company>())).Returns(new CompanyDto(Guid.Empty, "Acme", "ACME", null, null, null, null, null,
            true, 4, "INR", null, null, null, null, null, null, null, true, Now));
        return new CompanyLogoHandlers(_companies.Object, _tenant.Object, _storage.Object, new CompanyLogoStore(_storage.Object),
            new Mock<IUnitOfWork>().Object, mapper.Object);
    }

    private static UploadedFile File(byte[] bytes, string name = "logo.png") => new(new MemoryStream(bytes), name, "image/png", bytes.Length);

    [Fact]
    public async Task A_png_logo_is_stored_and_replaces_the_old_one()
    {
        var handlers = Handlers();
        _company.SetLogoFile("company-logos/old.png");
        var r = await handlers.Handle(new SetCompanyLogoCommand(File(TestImages.Png(8, 8, alpha: true))), CancellationToken.None);
        r.IsSuccess.Should().BeTrue(r.Message);
        _company.LogoFileKey.Should().Be("company-logos/new.png");
        _storage.Verify(s => s.DeleteAsync("company-logos/old.png", It.IsAny<CancellationToken>()), Times.Once);

        (await handlers.Handle(new RemoveCompanyLogoCommand(), CancellationToken.None)).IsSuccess.Should().BeTrue();
        _company.LogoFileKey.Should().BeNull();
    }

    [Fact]
    public async Task Large_or_unreadable_files_are_refused()
    {
        var handlers = Handlers();
        (await handlers.Handle(new SetCompanyLogoCommand(File(new byte[CompanyLimits.MaxLogoBytes + 1])), CancellationToken.None))
            .Message.Should().Be(CompanyMessages.LogoTooLarge);
        (await handlers.Handle(new SetCompanyLogoCommand(File(Encoding.ASCII.GetBytes("<svg onload=alert(1)>"), "logo.svg")), CancellationToken.None))
            .Message.Should().Be(CompanyMessages.LogoUnsupported);
        (await handlers.Handle(new SetCompanyLogoCommand(File(TestImages.Png(8, 8, interlaced: true))), CancellationToken.None))
            .Message.Should().Be(CompanyMessages.LogoUnsupported);
        (await handlers.Handle(new SetCompanyLogoCommand(null), CancellationToken.None)).Message.Should().Be(CompanyMessages.LogoMissing);
        _company.LogoFileKey.Should().BeNull();
        _storage.Verify(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- Email ----------

    [Fact]
    public void An_email_shows_the_logo_only_when_the_company_has_one()
    {
        EmailTemplateCatalog.Body("Hi", new Dictionary<string, string>(), "Acme", withLogo: true).Html.Should().Contain("cid:company-logo");
        EmailTemplateCatalog.Body("Hi", new Dictionary<string, string>(), "Acme").Html.Should().NotContain("<img");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_sender_attaches_the_logo_or_drops_the_picture_when_it_is_gone(bool hasLogo)
    {
        var (_, html) = EmailTemplateCatalog.Body("Hi", new Dictionary<string, string>(), "Acme", withLogo: true);
        var email = OutboundEmail.Queue(1, EmailKind.Notification, "a@example.com", "A", "Acme", null, "Hello", html, "Hi", Now);
        var outbox = new Mock<IEmailOutboxRepository>();
        outbox.Setup(o => o.GetDueAsync(It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<OutboundEmail> { email });
        var sent = new List<EmailEnvelope>();
        var transport = new Mock<IEmailTransport>();
        transport.Setup(t => t.SendAsync(It.IsAny<EmailEnvelope>(), It.IsAny<CancellationToken>())).Callback<EmailEnvelope, CancellationToken>((e, _) => sent.Add(e));
        var clock = new Mock<IDateTimeProvider>();
        clock.Setup(c => c.UtcNow).Returns(Now);
        var company = Company.Create("Acme", "ACME");
        _companies.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(company);
        var logos = new Mock<ICompanyLogoStore>();
        logos.Setup(l => l.LoadAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasLogo ? CompanyLogo.From(TestImages.Png(2, 2)) : null);

        await new EmailDispatcher(outbox.Object, transport.Object, new Mock<IUnitOfWork>().Object, clock.Object, NullLogger<EmailDispatcher>.Instance,
            _companies.Object, logos.Object).SendDueAsync();

        var e = sent.Should().ContainSingle().Subject;
        if (hasLogo)
        {
            e.InlineImage.Should().Match<EmailInlineImage>(i => i.ContentId == CompanyLimits.LogoContentId && i.ContentType == "image/png");
            e.HtmlBody.Should().Contain("cid:company-logo");
        }
        else
        {
            e.InlineImage.Should().BeNull();
            e.HtmlBody.Should().NotContain("<img");
        }
    }

    /// <summary>Every inflated stream of the file, in order (pages first).</summary>
    internal static List<byte[]> Streams(byte[] pdf)
    {
        var raw = Encoding.Latin1.GetString(pdf);
        var result = new List<byte[]>();
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(raw, @"/Length (\d+) >>\nstream\n|/Length (\d+) /Filter /FlateDecode >>\nstream\n"))
        {
            var length = int.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
            var start = m.Index + m.Length;
            var header = raw[Math.Max(0, raw.LastIndexOf("<<", m.Index, StringComparison.Ordinal))..m.Index];
            if (header.Contains("/DCTDecode")) { result.Add(pdf[start..(start + length)]); continue; }
            using var inflate = new ZLibStream(new MemoryStream(pdf, start, length), CompressionMode.Decompress);
            using var buffer = new MemoryStream();
            inflate.CopyTo(buffer);
            result.Add(buffer.ToArray());
        }

        return result;
    }
}

internal static class StreamText
{
    /// <summary>The bytes as Latin-1 text, for checking a page's drawing commands.</summary>
    public static string Text(this byte[] bytes) => Encoding.Latin1.GetString(bytes);
}
