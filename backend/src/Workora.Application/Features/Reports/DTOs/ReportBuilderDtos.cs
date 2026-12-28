namespace Workora.Application.Features.Reports.DTOs;

/// <summary>
/// A report of the builder: the data set, the columns in order, filters (all must hold), the period (data sets with dates),
/// an optional column to group by (then rows are counted and number columns summed) and the column to sort by.
/// </summary>
public sealed record ReportDefinitionDto(
    string Dataset,
    IReadOnlyList<string> Columns,
    IReadOnlyList<ReportFilterDto>? Filters = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? GroupBy = null,
    string? SortBy = null,
    bool SortDescending = false);

/// <summary>A condition on a column: <c>is</c>, <c>isNot</c>, <c>contains</c> (text), <c>gt</c> or <c>lt</c> (numbers and dates).</summary>
public sealed record ReportFilterDto(string Column, string Op, string? Value);

/// <summary>A column as the builder offers it: <c>text</c>, <c>number</c> or <c>date</c>.</summary>
public sealed record ReportColumnDto(string Key, string Label, string Type, bool IsDefault = false);

/// <summary>A data set the caller may report on.</summary>
public sealed record ReportDatasetDto(string Key, string Label, string Description, bool HasDates, IReadOnlyList<ReportColumnDto> Columns);

/// <summary>A saved report the caller sees: their own or one shared in the company.</summary>
public sealed record SavedReportDto(Guid Id, string Name, bool IsShared, bool IsMine, string OwnerName, DateTimeOffset SavedAt, ReportDefinitionDto Definition);

/// <summary>What the builder offers the caller.</summary>
public sealed record ReportBuilderOptionsDto(
    IReadOnlyList<ReportDatasetDto> Datasets,
    IReadOnlyList<SavedReportDto> Saved,
    bool CanExport,
    bool CanCombine,
    bool TeamOnly,
    string ScopeLabel,
    int PreviewRows,
    int MaxRows,
    int MaxDays);

/// <summary>A report's result: its columns and up to <c>PreviewRows</c> rows (dates as yyyy-MM-dd), and how many rows it has.</summary>
public sealed record ReportBuilderResultDto(IReadOnlyList<ReportColumnDto> Columns, IReadOnlyList<IReadOnlyList<object?>> Rows, int TotalRows, string ScopeLabel);
