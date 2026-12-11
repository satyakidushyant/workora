namespace Workora.Application.Common.Import;

/// <summary>A data row of an uploaded spreadsheet; <see cref="RowNumber"/> is the row number the user sees (the header is row 1).</summary>
public sealed record SpreadsheetRow(int RowNumber, IReadOnlyList<string> Cells)
{
    /// <summary>Gets the trimmed cell at <paramref name="column"/>, or an empty string past the end of the row.</summary>
    public string this[int column] => column >= 0 && column < Cells.Count ? Cells[column].Trim() : string.Empty;
}

/// <summary>The first sheet of an uploaded .xlsx or .csv file: its header row and its non-blank data rows.</summary>
public sealed record SpreadsheetTable(IReadOnlyList<string> Headers, IReadOnlyList<SpreadsheetRow> Rows);

/// <summary>The upload is not a spreadsheet Workora can read; the message is shown to the user.</summary>
public sealed class SpreadsheetFormatException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="SpreadsheetFormatException"/> class.</summary>
    public SpreadsheetFormatException(string message) : base(message)
    {
    }
}
