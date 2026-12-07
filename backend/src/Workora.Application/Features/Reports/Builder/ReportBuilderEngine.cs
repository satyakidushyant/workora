using System.Globalization;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;
using M = Workora.Shared.Constants.Messages.ReportBuilderMessages;

namespace Workora.Application.Features.Reports.Builder;

/// <summary>Limits of the report builder.</summary>
public static class ReportBuilderLimits
{
    /// <summary>The most rows a report reads.</summary>
    public const int MaxRows = 50_000;

    /// <summary>Rows shown on screen; the Excel file has them all.</summary>
    public const int PreviewRows = 200;

    /// <summary>The longest period.</summary>
    public const int MaxDays = 366;

    /// <summary>The most filters.</summary>
    public const int MaxFilters = 10;
}

/// <summary>
/// Works out a builder report from rows (pure): checks the definition, then filters, groups, sorts and lays out the rows.
/// </summary>
public static class ReportBuilderEngine
{
    /// <summary>The operators.</summary>
    public const string Is = "is", IsNot = "isNot", Contains = "contains", Greater = "gt", Less = "lt";

    /// <summary>The key of the row count when grouped.</summary>
    public const string RowsKey = "rows";

    /// <summary>A column of the result.</summary>
    public sealed record OutputColumn(string Key, string Label, ReportColumnType Type);

    /// <summary>A worked-out report: its columns and all its rows.</summary>
    public sealed record Built(IReadOnlyList<OutputColumn> Columns, IReadOnlyList<object?[]> Rows);

    /// <summary>The column type as the API names it.</summary>
    public static string TypeName(ReportColumnType type) => type switch
    {
        ReportColumnType.Number => "number",
        ReportColumnType.Date => "date",
        _ => "text"
    };

    /// <summary>The columns a caller may use in a data set.</summary>
    public static IEnumerable<ReportColumn> Usable(ReportDataset dataset, bool payroll) => dataset.Columns.Where(c => payroll || !c.NeedsPayroll);

    /// <summary>The definition with its column keys in the catalog's spelling and without repeats.</summary>
    public static ReportDefinitionDto Normalize(ReportDefinitionDto d, ReportDataset dataset) => d with
    {
        Dataset = dataset.Key,
        Columns = d.Columns.Select(c => dataset.Column(c)?.Key ?? c).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        Filters = (d.Filters ?? Array.Empty<ReportFilterDto>()).Select(f => f with { Column = dataset.Column(f.Column)?.Key ?? f.Column, Value = f.Value?.Trim() }).ToList(),
        GroupBy = string.IsNullOrWhiteSpace(d.GroupBy) ? null : dataset.Column(d.GroupBy)?.Key ?? d.GroupBy,
        SortBy = string.IsNullOrWhiteSpace(d.SortBy) ? null : d.SortBy,
        From = dataset.HasDates ? d.From : null,
        To = dataset.HasDates ? d.To : null
    };

    /// <summary>
    /// What is wrong with a definition (normalized); empty when it can run. <paramref name="payroll"/>: the caller sees payroll for
    /// the whole company.
    /// </summary>
    public static List<FieldError> Problems(ReportDefinitionDto d, bool payroll)
    {
        var errors = new List<FieldError>();
        var dataset = ReportBuilderCatalog.Find(d.Dataset);
        if (dataset == null)
        {
            errors.Add(new("dataset", M.ChooseDataset));
            return errors;
        }

        if (dataset.NeedsPayroll && !payroll)
        {
            errors.Add(new("dataset", M.PayrollNotAllowed));
            return errors;
        }

        ReportColumn? Usable(string? key) => dataset.Column(key) is { } c && (payroll || !c.NeedsPayroll) ? c : null;

        if (d.Columns.Count == 0) errors.Add(new("columns", M.ChooseColumns));
        foreach (var key in d.Columns.Where(k => Usable(k) == null))
        {
            errors.Add(new("columns", string.Format(M.UnknownColumnFormat, key)));
        }

        if (dataset.HasDates)
        {
            if (d.From == null) errors.Add(new("from", M.ChooseFrom));
            if (d.To == null) errors.Add(new("to", M.ChooseTo));
            if (d.From is { } from && d.To is { } to)
            {
                if (to < from) errors.Add(new("to", M.ToBeforeFrom));
                else if (to.DayNumber - from.DayNumber + 1 > ReportBuilderLimits.MaxDays) errors.Add(new("to", string.Format(M.AtMostDaysFormat, ReportBuilderLimits.MaxDays)));
            }
        }

        var filters = d.Filters ?? Array.Empty<ReportFilterDto>();
        if (filters.Count > ReportBuilderLimits.MaxFilters) errors.Add(new("filters", string.Format(M.AtMostFiltersFormat, ReportBuilderLimits.MaxFilters)));
        for (var i = 0; i < filters.Count && i < ReportBuilderLimits.MaxFilters; i++)
        {
            var f = filters[i];
            var column = Usable(f.Column);
            if (column == null)
            {
                errors.Add(new($"filters[{i}].column", string.Format(M.UnknownColumnFormat, f.Column)));
                continue;
            }

            if (!Allowed(column.Type, f.Op))
            {
                errors.Add(new($"filters[{i}].op", string.Format(M.FilterNotForTypeFormat, f.Op, column.Label)));
                continue;
            }

            if (string.IsNullOrWhiteSpace(f.Value)) errors.Add(new($"filters[{i}].value", M.EnterValue));
            else if (column.Type == ReportColumnType.Number && ParseNumber(f.Value) == null) errors.Add(new($"filters[{i}].value", M.EnterNumber));
            else if (column.Type == ReportColumnType.Date && ParseDate(f.Value) == null) errors.Add(new($"filters[{i}].value", M.EnterDate));
        }

        if (d.GroupBy != null && Usable(d.GroupBy) is not { Type: not ReportColumnType.Number }) errors.Add(new("groupBy", M.GroupByText));
        if (errors.Count == 0 && d.SortBy != null && Output(d, dataset).All(c => !string.Equals(c.Key, d.SortBy, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add(new("sortBy", M.SortByShown));
        }

        return errors;
    }

    private static bool Allowed(ReportColumnType type, string? op) => op switch
    {
        Is or IsNot => true,
        Contains => type == ReportColumnType.Text,
        Greater or Less => type != ReportColumnType.Text,
        _ => false
    };

    private static decimal? ParseNumber(string? text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>The columns of the result: the chosen ones, or when grouped the group, the row count and the sums of the chosen numbers.</summary>
    public static IReadOnlyList<OutputColumn> Output(ReportDefinitionDto d, ReportDataset dataset)
    {
        var chosen = d.Columns.Select(dataset.Column).OfType<ReportColumn>().ToList();
        if (d.GroupBy == null || dataset.Column(d.GroupBy) is not { } group)
        {
            return chosen.Select(c => new OutputColumn(c.Key, c.Label, c.Type)).ToList();
        }

        return new[] { new OutputColumn(group.Key, group.Label, group.Type), new OutputColumn(RowsKey, M.Rows, ReportColumnType.Number) }
            .Concat(chosen.Where(c => c.Type == ReportColumnType.Number && c.Key != group.Key)
                .Select(c => new OutputColumn(c.Key, string.Format(M.TotalFormat, c.Label.ToLowerInvariant()), ReportColumnType.Number)))
            .ToList();
    }

    /// <summary>Runs a checked, normalized definition over the rows read for it.</summary>
    public static Built Run(ReportDefinitionDto d, ReportDataset dataset, IEnumerable<object> rows, ReportRowContext ctx)
    {
        var filters = (d.Filters ?? Array.Empty<ReportFilterDto>()).Select(f => (Filter: f, Column: dataset.Column(f.Column)!)).ToList();
        var needed = d.Columns.Concat(filters.Select(f => f.Column.Key)).Concat(d.GroupBy == null ? Array.Empty<string>() : new[] { d.GroupBy })
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(dataset.Column).OfType<ReportColumn>().ToList();

        var values = rows
            .Select(r => needed.ToDictionary(c => c.Key, c => c.Value(r, ctx), StringComparer.OrdinalIgnoreCase))
            .Where(v => filters.All(f => Holds(v[f.Column.Key], f.Column.Type, f.Filter)))
            .ToList();

        var output = Output(d, dataset);
        List<object?[]> laidOut;
        if (d.GroupBy != null)
        {
            var sums = output.Skip(2).Select(c => c.Key).ToList();
            laidOut = values
                .GroupBy(v => v[d.GroupBy] is { } g ? Text(g) : null)
                .Select(g => new object?[] { g.First()[d.GroupBy], (decimal)g.Count() }
                    .Concat(sums.Select(k => (object?)g.Sum(v => v[k] as decimal? ?? 0m))).ToArray())
                .ToList();
        }
        else
        {
            laidOut = values.Select(v => output.Select(c => v[c.Key]).ToArray()).ToList();
        }

        var sortIndex = d.SortBy == null ? 0 : Math.Max(0, output.ToList().FindIndex(c => string.Equals(c.Key, d.SortBy, StringComparison.OrdinalIgnoreCase)));
        var ordered = Sort(laidOut, sortIndex, d.SortDescending);
        var result = ordered.Select(r => r.Select(Show).ToArray()).ToList();
        if (d.GroupBy != null)
        {
            foreach (var row in result) row[0] ??= M.Blank;
        }

        return new Built(output, result);
    }

    private static List<object?[]> Sort(List<object?[]> rows, int index, bool descending)
    {
        // Blanks last either way; ties keep the order rows were read in.
        var withValue = rows.Where(r => r[index] != null).ToList();
        var blank = rows.Where(r => r[index] == null);
        var sorted = descending
            ? withValue.OrderByDescending(r => r[index], ValueComparer.Instance)
            : withValue.OrderBy(r => r[index], ValueComparer.Instance);
        return sorted.Concat(blank).ToList();
    }

    private sealed class ValueComparer : IComparer<object?>
    {
        public static readonly ValueComparer Instance = new();

        public int Compare(object? x, object? y) => (x, y) switch
        {
            (decimal a, decimal b) => a.CompareTo(b),
            (DateOnly a, DateOnly b) => a.CompareTo(b),
            _ => string.Compare(Text(x), Text(y), StringComparison.OrdinalIgnoreCase)
        };
    }

    private static string Text(object? value) => value switch
    {
        null => string.Empty,
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal n => n.ToString(CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static object? Show(object? value) => value is DateOnly d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : value;

    private static bool Holds(object? value, ReportColumnType type, ReportFilterDto f)
    {
        if (value == null) return f.Op == IsNot;
        switch (type)
        {
            case ReportColumnType.Number:
            {
                var n = value as decimal? ?? 0m;
                var v = ParseNumber(f.Value) ?? 0m;
                return f.Op switch { Is => n == v, IsNot => n != v, Greater => n > v, Less => n < v, _ => false };
            }

            case ReportColumnType.Date:
            {
                var day = (DateOnly)value;
                var v = ParseDate(f.Value) ?? DateOnly.MinValue;
                return f.Op switch { Is => day == v, IsNot => day != v, Greater => day > v, Less => day < v, _ => false };
            }

            default:
            {
                var text = Text(value);
                var v = f.Value ?? string.Empty;
                return f.Op switch
                {
                    Is => string.Equals(text, v, StringComparison.OrdinalIgnoreCase),
                    IsNot => !string.Equals(text, v, StringComparison.OrdinalIgnoreCase),
                    Contains => text.Contains(v, StringComparison.OrdinalIgnoreCase),
                    _ => false
                };
            }
        }
    }

    /// <summary>The filters in words, for the Excel file: "Department is Sales; Days > 2".</summary>
    public static string Describe(ReportDefinitionDto d, ReportDataset dataset)
    {
        var parts = (d.Filters ?? Array.Empty<ReportFilterDto>()).Select(f =>
        {
            var label = dataset.Column(f.Column)?.Label ?? f.Column;
            var op = f.Op switch { Is => "is", IsNot => "is not", Contains => "contains", Greater => ">", Less => "<", _ => f.Op };
            return $"{label} {op} {f.Value}";
        }).ToList();
        return parts.Count == 0 ? M.None : string.Join("; ", parts);
    }
}
