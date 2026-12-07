using System.Text.RegularExpressions;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payheads.Common;

/// <summary>A problem with a payhead's fields: the field it belongs to and the message.</summary>
public sealed record PayheadProblem(string Field, string Message);

/// <summary>The fields of a payhead being added or changed.</summary>
public sealed record PayheadFields(string Code, string Name, ComponentType Type, PayheadCategory Category, CalculationType CalculationType,
    decimal DefaultValue, bool IsTaxable, string? Formula = null, bool IsPfWage = false, bool IsEsiWage = false);

/// <summary>
/// Rules of payheads. Codes are kept in capitals; PF, ESI, PT and TDS are the statutory codes compliance returns read, so they
/// must be deductions. A code used by a salary structure is the link to it, so it cannot change and the payhead cannot be removed.
/// </summary>
public static class PayheadRules
{
    private static readonly Regex CodeRegex = new(PayheadLimits.CodePattern, RegexOptions.Compiled);

    /// <summary>The codes compliance returns read from payslips.</summary>
    public static readonly IReadOnlySet<string> StatutoryCodes =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Workora.Shared.Constants.Domain.StatutoryCodes.Pf, Workora.Shared.Constants.Domain.StatutoryCodes.Esi, Workora.Shared.Constants.Domain.StatutoryCodes.Pt, Workora.Shared.Constants.Domain.StatutoryCodes.Tds };

    /// <summary>The code in the form it is stored.</summary>
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>True when compliance returns read lines with this code.</summary>
    public static bool IsStatutory(string code) => StatutoryCodes.Contains(code);

    /// <summary>The problem with a code on its own, or null.</summary>
    public static string? CodeProblem(string? code)
    {
        var c = Normalize(code);
        if (c.Length == 0) return PayheadMessages.EnterCode;
        if (c.Length > PayheadLimits.MaxCodeLength) return PayheadMessages.CodeTooLong;
        if (!CodeRegex.IsMatch(c)) return PayheadMessages.CodeCharacters;
        return c == PayrollCalculator.BasicCode ? PayheadMessages.BasicReserved : null;
    }

    /// <summary>The first problem with the fields against the company's other payheads, or null when they may be saved.</summary>
    public static PayheadProblem? Check(IReadOnlyCollection<Payhead> all, PayheadFields f, int? excludeId)
    {
        var code = Normalize(f.Code);
        var others = all.Where(p => p.Id != excludeId).ToList();
        var sameCode = others.FirstOrDefault(p => p.Code == code);
        if (sameCode != null) return new("code", string.Format(PayheadMessages.CodeTakenFormat, code, sameCode.Name));
        var sameName = others.FirstOrDefault(p => string.Equals(p.Name, f.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (sameName != null) return new("name", string.Format(PayheadMessages.NameTakenFormat, sameName.Name));
        if (IsStatutory(code) && f.Type != ComponentType.Deduction)
            return new("type", string.Format(PayheadMessages.StatutoryIsDeductionFormat, code));
        if (f.Category == PayheadCategory.Reimbursement && f.Type != ComponentType.Earning)
            return new("type", PayheadMessages.ReimbursementIsEarning);
        if (f.Category == PayheadCategory.Reimbursement && (f.IsPfWage || f.IsEsiWage))
            return new(f.IsPfWage ? "isPfWage" : "isEsiWage", PayheadMessages.ReimbursementNotWages);
        if (f.CalculationType == CalculationType.Formula)
        {
            // A payhead's formula may use the usual names and the company's other payheads; the structure checks the order.
            var known = PayFormula.AlwaysKnown.Concat(others.Select(p => p.Code));
            if (f.Type == ComponentType.Deduction) known = known.Concat(PayFormula.DeductionOnly);
            var formula = PayFormula.Problem(f.Formula, known, f.Type == ComponentType.Deduction, code);
            if (formula != null) return new("formula", formula);
        }

        return null;
    }

    /// <summary>The number of salary structures using a code.</summary>
    public static int UsedIn(IReadOnlyDictionary<string, int> usage, string code) => usage.TryGetValue(Normalize(code), out var n) ? n : 0;
}
