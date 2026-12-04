namespace Workora.Application.Common.Export;

/// <summary>
/// One worksheet: a bold heading row, then rows of cells. A cell may be a string, a number, a date or null (left empty).
/// </summary>
public sealed record XlsxSheet(string Name, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object?>> Rows);
