using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Import;

/// <summary>
/// Reads the first sheet of an .xlsx workbook or a .csv file into text cells, without a spreadsheet library. Dates in .xlsx
/// files arrive as Excel serial numbers; callers parse them. Blank rows are skipped but row numbers stay as the user sees them.
/// </summary>
public static class SpreadsheetReader
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>The largest uncompressed part read from an .xlsx file, against zip bombs.</summary>
    private const long MaxPartBytes = 32L * 1024 * 1024;

    /// <summary>Reads <paramref name="content"/>; the file name's extension decides the format.</summary>
    /// <exception cref="SpreadsheetFormatException">The file is not a readable .xlsx or .csv file.</exception>
    public static SpreadsheetTable Read(byte[] content, string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        var rows = extension switch
        {
            ".xlsx" => ReadXlsx(content),
            ".csv" => ReadCsv(content),
            _ => throw new SpreadsheetFormatException(ImportMessages.UseXlsxOrCsv),
        };

        var nonBlank = rows.Where(r => r.Cells.Any(c => !string.IsNullOrWhiteSpace(c))).ToList();
        if (nonBlank.Count == 0)
        {
            throw new SpreadsheetFormatException(ImportMessages.FileIsEmpty);
        }

        var header = nonBlank[0];
        return new SpreadsheetTable(header.Cells.Select(c => c.Trim()).ToList(), nonBlank.Skip(1).ToList());
    }

    /// <summary>Parses CSV text (RFC 4180: quoted fields, doubled quotes, line breaks inside quotes). A header with more
    /// semicolons than commas switches the separator to a semicolon, as Excel writes in some locales.</summary>
    public static List<SpreadsheetRow> ReadCsv(byte[] content)
    {
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(content);
        }
        catch (DecoderFallbackException)
        {
            // Not UTF-8: Excel's "CSV" save uses the Windows code page.
            text = Encoding.Latin1.GetString(content);
        }

        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        var firstLine = text.Split('\n', 2)[0];
        var separator = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',';

        var rows = new List<SpreadsheetRow>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        var rowNumber = 1;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    cell.Append(ch);
                }

                continue;
            }

            if (ch == '"' && cell.Length == 0)
            {
                quoted = true;
            }
            else if (ch == separator)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                cells.Add(cell.ToString());
                cell.Clear();
                rows.Add(new SpreadsheetRow(rowNumber++, cells));
                cells = new List<string>();
            }
            else
            {
                cell.Append(ch);
            }
        }

        if (cell.Length > 0 || cells.Count > 0)
        {
            cells.Add(cell.ToString());
            rows.Add(new SpreadsheetRow(rowNumber, cells));
        }

        return rows;
    }

    /// <summary>Reads the first worksheet of an .xlsx workbook.</summary>
    public static List<SpreadsheetRow> ReadXlsx(byte[] content)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
            var sharedStrings = ReadSharedStrings(zip);
            var sheet = zip.GetEntry(FirstSheetPath(zip)) ?? throw new SpreadsheetFormatException(ImportMessages.FileCouldNotBeRead);
            return ReadSheet(sheet, sharedStrings);
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or IOException)
        {
            throw new SpreadsheetFormatException(ImportMessages.FileCouldNotBeRead);
        }
    }

    private static readonly XNamespace M = Main;
    private static readonly XNamespace R = RelNs;
    private static readonly XNamespace P = PackageRel;

    private static string FirstSheetPath(ZipArchive zip)
    {
        const string fallback = "xl/worksheets/sheet1.xml";
        var workbook = zip.GetEntry("xl/workbook.xml");
        var rels = zip.GetEntry("xl/_rels/workbook.xml.rels");
        if (workbook == null || rels == null)
        {
            return fallback;
        }

        var relationId = (string?)Load(workbook).Descendants(M + "sheet").FirstOrDefault()?.Attribute(R + "id");
        var target = (string?)Load(rels).Descendants(P + "Relationship")
            .FirstOrDefault(r => (string?)r.Attribute("Id") == relationId)?.Attribute("Target");
        if (string.IsNullOrEmpty(target))
        {
            return fallback;
        }

        return target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
    }

    private static List<string> ReadSharedStrings(ZipArchive zip)
    {
        var entry = zip.GetEntry("xl/sharedStrings.xml");
        if (entry == null)
        {
            return [];
        }

        // Rich text runs are joined; phonetic hints (rPh) are not part of the text.
        return Load(entry).Root?.Elements(M + "si")
            .Select(si => string.Concat(si.Descendants(M + "t").Where(t => t.Ancestors(M + "rPh").FirstOrDefault() == null).Select(t => t.Value)))
            .ToList() ?? [];
    }

    private static List<SpreadsheetRow> ReadSheet(ZipArchiveEntry sheet, IReadOnlyList<string> sharedStrings)
    {
        var rows = new List<SpreadsheetRow>();
        var rowNumber = 0;
        foreach (var row in Load(sheet).Descendants(M + "row"))
        {
            rowNumber = int.TryParse((string?)row.Attribute("r"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var r) ? r : rowNumber + 1;
            var cells = new List<string>();
            foreach (var cell in row.Elements(M + "c"))
            {
                var column = ColumnIndex((string?)cell.Attribute("r")) ?? cells.Count;
                while (cells.Count <= column)
                {
                    cells.Add(string.Empty);
                }

                cells[column] = CellText(cell, sharedStrings);
            }

            rows.Add(new SpreadsheetRow(rowNumber, cells));
        }

        return rows;
    }

    private static string CellText(XElement cell, IReadOnlyList<string> sharedStrings)
    {
        var value = (string?)cell.Element(M + "v");
        return (string?)cell.Attribute("t") switch
        {
            "s" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i >= 0 && i < sharedStrings.Count => sharedStrings[i],
            "inlineStr" => string.Concat(cell.Descendants(M + "t").Select(t => t.Value)),
            "b" => value == "1" ? "TRUE" : "FALSE",
            _ => value ?? string.Empty,
        };
    }

    /// <summary>The zero-based column of a cell reference such as <c>C12</c>.</summary>
    public static int? ColumnIndex(string? reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return null;
        }

        var index = 0;
        var letters = 0;
        foreach (var ch in reference)
        {
            if (ch is < 'A' or > 'Z')
            {
                break;
            }

            index = (index * 26) + (ch - 'A' + 1);
            letters++;
        }

        return letters == 0 ? null : index - 1;
    }

    private static XDocument Load(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxPartBytes)
        {
            throw new SpreadsheetFormatException(ImportMessages.FileCouldNotBeRead);
        }

        using var reader = XmlReader.Create(entry.Open(), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            CloseInput = true,
        });
        return XDocument.Load(reader);
    }
}
