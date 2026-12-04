using System.Globalization;
using System.IO.Compression;
using System.Text;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.Application.Common.Export;

/// <summary>
/// Writes worksheets as an Excel (.xlsx) workbook: plain Open XML parts in a zip, with no third-party library.
/// Text is written as inline strings, so nothing in a cell is read as a formula.
/// </summary>
public static class XlsxWriter
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const int MaxSheetName = 31;

    /// <summary>The content type of the files it writes.</summary>
    public const string ContentType = ContentTypes.Xlsx;

    /// <summary>Writes <paramref name="sheets"/> into a new workbook, positioned at its start.</summary>
    public static MemoryStream Write(IReadOnlyList<XlsxSheet> sheets)
    {
        var names = SheetNames(sheets);
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypesXml(sheets.Count));
            Add(zip, "_rels/.rels",
                $"<Relationships xmlns=\"{PackageRel}\"><Relationship Id=\"rId1\" Type=\"{Rel}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add(zip, "xl/workbook.xml", WorkbookXml(names));
            Add(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml(sheets.Count));
            Add(zip, "xl/styles.xml", StylesXml);
            for (var i = 0; i < sheets.Count; i++)
            {
                Add(zip, $"xl/worksheets/sheet{i + 1}.xml", SheetXml(sheets[i]));
            }
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>The column letters of a 0-based column index: 0 is A, 26 is AA.</summary>
    public static string Column(int index)
    {
        var letters = string.Empty;
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
        {
            letters = (char)('A' + (n - 1) % 26) + letters;
        }

        return letters;
    }

    /// <summary>Text made safe for XML: escaped, without characters XML cannot hold.</summary>
    public static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            switch (ch)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                default:
                    if (ch >= 0x20 || ch is '\t' or '\n' or '\r') sb.Append(ch);
                    break;
            }
        }

        return sb.ToString();
    }

    private static List<string> SheetNames(IReadOnlyList<XlsxSheet> sheets)
    {
        var names = new List<string>();
        foreach (var sheet in sheets)
        {
            var clean = new string(sheet.Name.Where(c => c is not ('[' or ']' or ':' or '*' or '?' or '/' or '\\')).ToArray()).Trim();
            if (clean.Length == 0) clean = $"Sheet{names.Count + 1}";
            if (clean.Length > MaxSheetName) clean = clean[..MaxSheetName];
            var name = clean;
            for (var n = 2; names.Contains(name, StringComparer.OrdinalIgnoreCase); n++)
            {
                var suffix = $" ({n})";
                name = (clean.Length + suffix.Length > MaxSheetName ? clean[..(MaxSheetName - suffix.Length)] : clean) + suffix;
            }

            names.Add(name);
        }

        return names;
    }

    private static void Add(ZipArchive zip, string path, string xml)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        writer.Write(xml);
    }

    private static string ContentTypesXml(int sheetCount)
    {
        var sb = new StringBuilder("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        sb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        sb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        sb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        sb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        for (var i = 1; i <= sheetCount; i++)
        {
            sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }

        return sb.Append("</Types>").ToString();
    }

    private static string WorkbookXml(IReadOnlyList<string> names)
    {
        var sb = new StringBuilder($"<workbook xmlns=\"{Main}\" xmlns:r=\"{Rel}\"><sheets>");
        for (var i = 0; i < names.Count; i++)
        {
            sb.Append($"<sheet name=\"{Escape(names[i])}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
        }

        return sb.Append("</sheets></workbook>").ToString();
    }

    private static string WorkbookRelsXml(int sheetCount)
    {
        var sb = new StringBuilder($"<Relationships xmlns=\"{PackageRel}\">");
        for (var i = 1; i <= sheetCount; i++)
        {
            sb.Append($"<Relationship Id=\"rId{i}\" Type=\"{Rel}/worksheet\" Target=\"worksheets/sheet{i}.xml\"/>");
        }

        sb.Append($"<Relationship Id=\"rId{sheetCount + 1}\" Type=\"{Rel}/styles\" Target=\"styles.xml\"/>");
        return sb.Append("</Relationships>").ToString();
    }

    // Styles: 0 plain, 1 bold heading, 2 number with two decimals.
    private const string StylesXml =
        "<styleSheet xmlns=\"" + Main + "\">" +
        "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
        "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
        "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
        "<cellXfs count=\"3\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
        "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
        "<xf numFmtId=\"4\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs>" +
        "</styleSheet>";

    private static string SheetXml(XlsxSheet sheet)
    {
        var columns = Math.Max(sheet.Headers.Count, sheet.Rows.Count == 0 ? 0 : sheet.Rows.Max(r => r.Count));
        var sb = new StringBuilder($"<worksheet xmlns=\"{Main}\">");
        if (columns > 0)
        {
            sb.Append($"<cols><col min=\"1\" max=\"{columns}\" width=\"22\" customWidth=\"1\"/></cols>");
        }

        sb.Append("<sheetData>");
        var row = 1;
        if (sheet.Headers.Count > 0)
        {
            AppendRow(sb, row++, sheet.Headers.Cast<object?>().ToList(), heading: true);
        }

        foreach (var cells in sheet.Rows)
        {
            AppendRow(sb, row++, cells, heading: false);
        }

        return sb.Append("</sheetData></worksheet>").ToString();
    }

    private static void AppendRow(StringBuilder sb, int row, IReadOnlyList<object?> cells, bool heading)
    {
        sb.Append($"<row r=\"{row}\">");
        for (var i = 0; i < cells.Count; i++)
        {
            var reference = $"{Column(i)}{row}";
            switch (cells[i])
            {
                case null:
                    break;
                case int or long or short:
                    sb.Append($"<c r=\"{reference}\"><v>{Convert.ToString(cells[i], CultureInfo.InvariantCulture)}</v></c>");
                    break;
                case decimal or double or float:
                    sb.Append($"<c r=\"{reference}\" s=\"2\"><v>{Convert.ToString(cells[i], CultureInfo.InvariantCulture)}</v></c>");
                    break;
                case DateOnly date:
                    AppendText(sb, reference, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), heading);
                    break;
                default:
                    AppendText(sb, reference, Convert.ToString(cells[i], CultureInfo.InvariantCulture) ?? string.Empty, heading);
                    break;
            }
        }

        sb.Append("</row>");
    }

    private static void AppendText(StringBuilder sb, string reference, string text, bool heading) =>
        sb.Append($"<c r=\"{reference}\" t=\"inlineStr\"{(heading ? " s=\"1\"" : string.Empty)}><is><t xml:space=\"preserve\">{Escape(text)}</t></is></c>");
}
