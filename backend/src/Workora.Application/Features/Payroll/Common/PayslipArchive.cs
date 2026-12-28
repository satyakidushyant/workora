using System.Globalization;
using System.IO.Compression;
using Workora.Application.Features.Companies.Common;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Payslips of a run as print-ready pages (FR-28.4): one HTML page per employee with the issuing company's name, address and logo, and
/// an index page, in a ZIP. Each page prints on one A4 sheet from any browser (Print, or Save as PDF). Every value is HTML-encoded.
/// </summary>
public static partial class PayslipArchive
{
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

    /// <summary>"payslips-2026-11.zip", or "payslips-2026-11-off-cycle-3f2a9c1e.zip" for an off-cycle run.</summary>
    public static string ZipName(PayslipArchiveRun run) =>
        $"payslips-{run.PeriodYear}-{run.PeriodMonth:D2}" + (run.RunType == PayrollRunType.OffCycle ? $"-off-cycle-{run.Uuid.ToString("N")[..8]}" : "") + ".zip";

    /// <summary>"E001-asha-rao.html"; a second file of the same name gets "-2".</summary>
    public static string FileName(PayslipArchiveSlip slip, ISet<string> taken)
    {
        var stem = Slug($"{slip.EmployeeCode}-{slip.EmployeeName}");
        if (stem.Length == 0) stem = "payslip";
        var name = stem + ".html";
        for (var i = 2; !taken.Add(name); i++) name = $"{stem}-{i}.html";
        return name;
    }

    /// <summary>The ZIP: every payslip as a page and a PDF, and index.html.</summary>
    public static byte[] Build(PayslipArchiveRun run, IReadOnlyList<PayslipArchiveSlip> slips, CompanyLogo? logo = null)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "index.html" };
            var files = new List<(PayslipArchiveSlip Slip, string File)>();
            foreach (var slip in slips)
            {
                var file = FileName(slip, taken);
                files.Add((slip, file));
                Add(zip, file, Page(run, slip, logo));
                Add(zip, PdfName(file), PayslipPdf.Build(run, slip, logo));
            }

            Add(zip, "index.html", Index(run, files));
        }

        return buffer.ToArray();
    }

    /// <summary>One employee's payslip page.</summary>
    public static string Page(PayslipArchiveRun run, PayslipArchiveSlip slip, CompanyLogo? logo = null)
    {
        var issuer = run.Issuer;
        var title = $"{(run.RunType == PayrollRunType.OffCycle ? "Off-cycle payslip" : "Payslip")} · {Month(run)}";
        var earnings = slip.Lines.Where(l => l.Type == ComponentType.Earning).ToList();
        var deductions = slip.Lines.Where(l => l.Type != ComponentType.Earning).ToList();
        var html = new StringBuilder();
        Head(html, $"{title} · {slip.EmployeeName}");
        html.Append("<header class=\"top\"><div>");
        if (logo != null) html.Append($"<img class=\"logo\" src=\"{E(logo.DataUri)}\" alt=\"\">");
        html.Append($"<h1>{E(issuer.Name)}</h1>");
        foreach (var line in new[] { issuer.Address, Join(issuer.Phone, issuer.Email, issuer.Website) }.Concat(IdLines(issuer)).Where(l => !string.IsNullOrWhiteSpace(l)))
        {
            html.Append($"<p class=\"muted\">{E(line!)}</p>");
        }

        html.Append($"</div><div class=\"right\"><h2>{E(title)}</h2>");
        if (run.RunType == PayrollRunType.OffCycle && !string.IsNullOrWhiteSpace(run.Reason)) html.Append($"<p class=\"muted\">{E(run.Reason!)}</p>");
        html.Append("</div></header>");

        html.Append("<table class=\"facts\"><tbody>");
        Fact(html, "Employee", slip.EmployeeName, "Employee code", slip.EmployeeCode);
        Fact(html, "Designation", slip.Designation, "Department", slip.Department);
        Fact(html, "Date of joining", slip.JoiningDate?.ToString("d MMM yyyy", CultureInfo.InvariantCulture), "Pay period", Month(run));
        if (slip.PaidDays.HasValue) Fact(html, "Paid days", Days(slip.PaidDays.Value), "Loss of pay days", Days(slip.LopDays ?? 0));
        html.Append("</tbody></table>");

        html.Append("<div class=\"cols\">");
        Lines(html, "Earnings", earnings, "Gross pay", slip.Gross, issuer.Currency);
        Lines(html, "Deductions", deductions, "Total deductions", slip.Deductions, issuer.Currency);
        html.Append("</div>");

        html.Append($"<div class=\"net\"><div><p class=\"muted\">Net pay</p><p class=\"big\">{E(Money(slip.Net, issuer.Currency))}</p>");
        if (IsRupee(issuer.Currency) && AmountInWords.Rupees(slip.Net) is { } words) html.Append($"<p class=\"muted\">{E(words)}</p>");
        html.Append($"</div><div class=\"right\"><p>{E(Payment(slip))}</p></div></div>");
        html.Append("<p class=\"foot\">This is a computer-generated payslip and needs no signature.</p>");
        html.Append("</main></body></html>");
        return html.ToString();
    }

    /// <summary>The index page: every employee with gross, deductions and net, linking to their page.</summary>
    public static string Index(PayslipArchiveRun run, IReadOnlyList<(PayslipArchiveSlip Slip, string File)> files)
    {
        var currency = run.Issuer.Currency;
        var html = new StringBuilder();
        Head(html, $"Payslips · {Month(run)} · {run.Issuer.Name}");
        html.Append($"<h1>{E(run.Issuer.Name)}</h1><h2>{E((run.RunType == PayrollRunType.OffCycle ? "Off-cycle payslips" : "Payslips") + " · " + Month(run))}</h2>");
        html.Append($"<p class=\"muted\">{files.Count} {(files.Count == 1 ? "payslip" : "payslips")}. Open a page to print it, or take the PDF.</p>");
        html.Append("<table class=\"list\"><thead><tr><th>Code</th><th>Employee</th><th class=\"num\">Gross</th><th class=\"num\">Deductions</th><th class=\"num\">Net pay</th><th>PDF</th></tr></thead><tbody>");
        foreach (var (slip, file) in files)
        {
            html.Append($"<tr><td>{E(slip.EmployeeCode)}</td><td><a href=\"{E(file)}\">{E(slip.EmployeeName)}</a></td>")
                .Append($"<td class=\"num\">{E(Money(slip.Gross, currency))}</td><td class=\"num\">{E(Money(slip.Deductions, currency))}</td>")
                .Append($"<td class=\"num\">{E(Money(slip.Net, currency))}</td><td><a href=\"{E(PdfName(file))}\">PDF</a></td></tr>");
        }

        html.Append("</tbody><tfoot><tr><th></th><th>Total</th>")
            .Append($"<th class=\"num\">{E(Money(files.Sum(f => f.Slip.Gross), currency))}</th>")
            .Append($"<th class=\"num\">{E(Money(files.Sum(f => f.Slip.Deductions), currency))}</th>")
            .Append($"<th class=\"num\">{E(Money(files.Sum(f => f.Slip.Net), currency))}</th><th></th></tr></tfoot></table></main></body></html>");
        return html.ToString();
    }

    /// <summary>"₹1,23,456.00" for rupees, else "USD 1,23,456.00".</summary>
    public static string Money(decimal value, string currency) =>
        (IsRupee(currency) ? "₹" : currency.Trim().ToUpperInvariant() + " ") + value.ToString("N2", India);

    internal static bool IsRupee(string currency) => string.Equals(currency?.Trim(), "INR", StringComparison.OrdinalIgnoreCase);

    internal static string Month(PayslipArchiveRun run) =>
        new DateTime(run.PeriodYear, run.PeriodMonth, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    internal static string Days(decimal days) => days == Math.Floor(days) ? days.ToString("0", CultureInfo.InvariantCulture) : days.ToString("0.#", CultureInfo.InvariantCulture);

    internal static string Payment(PayslipArchiveSlip slip) => slip.PaymentStatus switch
    {
        PaymentStatus.Paid when slip.PaymentDate.HasValue => $"Paid on {slip.PaymentDate.Value.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}",
        PaymentStatus.Paid => "Paid",
        _ => "Not paid yet"
    };

    internal static string? Join(params string?[] parts)
    {
        var shown = parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()).ToList();
        return shown.Count == 0 ? null : string.Join(" · ", shown);
    }

    /// <summary>
    /// The issuer's registrations as printed under its address: CIN, PAN and TAN, then GSTIN, PF and ESIC codes for a rupee
    /// company (FR-06.7); its tax id and registration number otherwise.
    /// </summary>
    public static IReadOnlyList<string> IdLines(PayslipIssuer issuer)
    {
        static string? Id(string label, string? value) => string.IsNullOrWhiteSpace(value) ? null : $"{label} {value.Trim()}";
        var lines = IsRupee(issuer.Currency)
            ? new[]
            {
                Join(Id("CIN", issuer.RegistrationNumber), Id("PAN", issuer.TaxId), Id("TAN", issuer.Tan)),
                Join(Id("GSTIN", issuer.Gstin), Id("PF code", issuer.PfEstablishmentCode), Id("ESIC code", issuer.EsicEmployerCode)),
            }
            : new[] { Join(Id("Tax ID", issuer.TaxId), Id("Registration", issuer.RegistrationNumber)) };
        return lines.Where(l => l != null).Select(l => l!).ToList();
    }

    private static void Fact(StringBuilder html, string label1, string? value1, string label2, string? value2) =>
        html.Append($"<tr><th>{E(label1)}</th><td>{E(value1 ?? "—")}</td><th>{E(label2)}</th><td>{E(value2 ?? "—")}</td></tr>");

    private static void Lines(StringBuilder html, string title, IReadOnlyList<PayslipArchiveLine> lines, string totalLabel, decimal total, string currency)
    {
        html.Append($"<table class=\"lines\"><thead><tr><th>{E(title)}</th><th class=\"num\">Amount</th></tr></thead><tbody>");
        if (lines.Count == 0) html.Append("<tr><td class=\"muted\">None</td><td></td></tr>");
        foreach (var line in lines) html.Append($"<tr><td>{E(line.Name)}</td><td class=\"num\">{E(Money(line.Amount, currency))}</td></tr>");
        html.Append($"</tbody><tfoot><tr><th>{E(totalLabel)}</th><th class=\"num\">{E(Money(total, currency))}</th></tr></tfoot></table>");
    }

    private static void Head(StringBuilder html, string title) =>
        html.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append($"<title>{E(title)}</title><style>{Css}</style></head><body><main>");

    private static string PdfName(string htmlFile) => Path.ChangeExtension(htmlFile, ".pdf");

    private static void Add(ZipArchive zip, string name, string content) => Add(zip, name, Encoding.UTF8.GetBytes(content));

    private static void Add(ZipArchive zip, string name, byte[] bytes)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string Slug(string text)
    {
        var slug = NotSlug().Replace(text.Normalize(NormalizationForm.FormKD).ToLowerInvariant(), "-").Trim('-');
        return slug.Length > 80 ? slug[..80].TrimEnd('-') : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlug();

    private const string Css =
        "@page{size:A4;margin:14mm}*{box-sizing:border-box}body{margin:0;font:13px/1.45 system-ui,-apple-system,'Segoe UI',Roboto,Arial,sans-serif;color:#0f172a;background:#fff}" +
        "main{max-width:800px;margin:0 auto;padding:24px}h1{font-size:20px;margin:0 0 4px}h2{font-size:15px;margin:0 0 4px;font-weight:600}p{margin:2px 0}" +
        ".muted{color:#64748b}.top{display:flex;justify-content:space-between;gap:24px;border-bottom:2px solid #0f172a;padding-bottom:12px;margin-bottom:16px}" +
        ".right{text-align:right}.logo{max-height:48px;max-width:180px;display:block;margin-bottom:8px}table{width:100%;border-collapse:collapse}" +
        ".facts{margin-bottom:16px}.facts th{text-align:left;font-weight:500;color:#64748b;width:18%;padding:4px 8px 4px 0}.facts td{padding:4px 16px 4px 0}" +
        ".cols{display:grid;grid-template-columns:1fr 1fr;gap:16px}.lines th,.lines td,.list th,.list td{padding:6px 8px;border-bottom:1px solid #e2e8f0;text-align:left}" +
        ".lines thead th,.list thead th{background:#f1f5f9;font-weight:600}.lines tfoot th,.list tfoot th{border-top:2px solid #cbd5e1;font-weight:600}" +
        ".num{text-align:right!important;font-variant-numeric:tabular-nums}.net{display:flex;justify-content:space-between;align-items:center;margin-top:16px;" +
        "padding:12px 16px;background:#f1f5f9;border-radius:8px}.big{font-size:22px;font-weight:700;font-variant-numeric:tabular-nums}" +
        ".foot{margin-top:24px;font-size:11px;color:#94a3b8;text-align:center}a{color:#1d4ed8}@media print{main{padding:0}.net{background:#f1f5f9;" +
        "-webkit-print-color-adjust:exact;print-color-adjust:exact}a{color:inherit;text-decoration:none}}";
}
