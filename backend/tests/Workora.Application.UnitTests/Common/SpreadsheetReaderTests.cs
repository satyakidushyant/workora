using System.IO.Compression;
using System.Text;
using FluentAssertions;
using Workora.Application.Common.Export;
using Workora.Application.Common.Import;

namespace Workora.Application.UnitTests.Common;

/// <summary>Reading uploaded .xlsx and .csv files (FR-13.5).</summary>
public class SpreadsheetReaderTests
{
    [Fact]
    public void Csv_with_quotes_line_breaks_and_a_bom_is_read()
    {
        var csv = "\uFEFFName,Address,Note\r\n\"Rao, Asha\",\"12 \"\"A\"\" St\nPune\",x\r\n,,\r\nRavi,Delhi,\r\n";
        var table = SpreadsheetReader.Read(Encoding.UTF8.GetBytes(csv), "people.CSV");

        table.Headers.Should().Equal("Name", "Address", "Note");
        table.Rows.Should().HaveCount(2);
        table.Rows[0][0].Should().Be("Rao, Asha");
        table.Rows[0][1].Should().Be("12 \"A\" St\nPune");
        table.Rows[1].RowNumber.Should().Be(4, "a quoted multi-line cell is one row in Excel, and blank row 3 is skipped");
        table.Rows[1][0].Should().Be("Ravi");
    }

    [Fact]
    public void Semicolon_csv_from_excel_is_read()
    {
        var table = SpreadsheetReader.Read(Encoding.UTF8.GetBytes("First name;Last name\nAsha;Rao\n"), "a.csv");

        table.Headers.Should().Equal("First name", "Last name");
        table.Rows.Single()[1].Should().Be("Rao");
    }

    [Fact]
    public void Xlsx_written_by_workora_reads_back()
    {
        var sheets = new List<XlsxSheet>
        {
            new("Employees", ["First name", "Joining date"], [["Asha", "2026-04-01"], [null, null], ["Ravi", 45383]]),
            new("Other", ["Ignored"], [["x"]]),
        };
        using var stream = XlsxWriter.Write(sheets);

        var table = SpreadsheetReader.Read(stream.ToArray(), "template.xlsx");

        table.Headers.Should().Equal("First name", "Joining date");
        table.Rows.Select(r => r[0]).Should().Equal("Asha", "Ravi");
        table.Rows[1][1].Should().Be("45383");
    }

    [Fact]
    public void Xlsx_with_shared_strings_and_gaps_is_read()
    {
        var bytes = Workbook(
            "<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><si><t>Email</t></si><si><r><t>as</t></r><r><t>ha@x.com</t></r></si><si><t>Phone</t></si></sst>",
            "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>"
            + "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"C1\" t=\"s\"><v>2</v></c></row>"
            + "<row r=\"4\"><c r=\"A4\" t=\"s\"><v>1</v></c><c r=\"C4\"><v>9820012345</v></c></row>"
            + "</sheetData></worksheet>");

        var table = SpreadsheetReader.Read(bytes, "book.xlsx");

        table.Headers.Should().Equal("Email", "", "Phone");
        table.Rows.Single().RowNumber.Should().Be(4);
        table.Rows.Single()[0].Should().Be("asha@x.com");
        table.Rows.Single()[2].Should().Be("9820012345");
    }

    [Theory]
    [InlineData("data.pdf")]
    [InlineData("data.xls")]
    public void Other_files_are_refused(string name)
    {
        var act = () => SpreadsheetReader.Read([1, 2, 3], name);
        act.Should().Throw<SpreadsheetFormatException>();
    }

    [Fact]
    public void A_broken_xlsx_is_refused_not_crashed_on()
    {
        var act = () => SpreadsheetReader.Read(Encoding.UTF8.GetBytes("not a zip"), "x.xlsx");
        act.Should().Throw<SpreadsheetFormatException>();
    }

    [Theory]
    [InlineData("A1", 0)]
    [InlineData("C12", 2)]
    [InlineData("Z3", 25)]
    [InlineData("AA1", 26)]
    public void Cell_references_give_the_column(string reference, int column)
    {
        SpreadsheetReader.ColumnIndex(reference).Should().Be(column);
    }

    private static byte[] Workbook(string sharedStrings, string sheet)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            void Add(string name, string text)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(text);
            }

            Add("xl/sharedStrings.xml", sharedStrings);
            Add("xl/worksheets/sheet1.xml", sheet);
        }

        return stream.ToArray();
    }
}
