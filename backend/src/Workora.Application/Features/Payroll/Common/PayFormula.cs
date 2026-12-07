using System.Globalization;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>A formula that a formula payhead or salary structure line cannot be read as.</summary>
public sealed class PayFormulaException(string message) : Exception(message);

/// <summary>
/// Pay formulas: numbers, + - * /, brackets, comparisons (&gt; &lt; &gt;= &lt;= = &lt;&gt;, true is 1), the functions MIN, MAX,
/// ROUND(x[, places]), FLOOR, CEIL, ABS and IF(condition, then, else), and names: BASIC (the basic for the days paid),
/// MONTHLY_BASIC, PAID_DAYS, MONTH_DAYS, GROSS (deductions only) and the codes of lines worked out before. Division by
/// zero gives 0; payroll never pays a formula line below 0.
/// </summary>
public static class PayFormula
{
    /// <summary>The basic for the days paid.</summary>
    public const string Basic = "BASIC";

    /// <summary>The full monthly basic.</summary>
    public const string MonthlyBasic = "MONTHLY_BASIC";

    /// <summary>The days paid in the month.</summary>
    public const string PaidDays = "PAID_DAYS";

    /// <summary>The days in the month.</summary>
    public const string MonthDays = "MONTH_DAYS";

    /// <summary>The gross earnings; deductions only.</summary>
    public const string Gross = "GROSS";

    /// <summary>PF (EPF) wages: the basic and the earnings that count towards PF (deductions only).</summary>
    public const string PfWages = "PF_WAGES";

    /// <summary>ESI wages: the earnings that count towards ESI (deductions only).</summary>
    public const string EsiWages = "ESI_WAGES";

    /// <summary>What deductions may use besides the lines: the gross and the statutory wages.</summary>
    public static readonly IReadOnlyList<string> DeductionOnly = new[] { Gross, PfWages, EsiWages };

    /// <summary>The names every formula may use.</summary>
    public static readonly IReadOnlyList<string> AlwaysKnown = new[] { Basic, MonthlyBasic, PaidDays, MonthDays };

    private static readonly Dictionary<string, (int Min, int Max, string Takes)> Functions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MIN"] = (1, 20, "one or more values"),
        ["MAX"] = (1, 20, "one or more values"),
        ["ROUND"] = (1, 2, "a value and, optionally, the places"),
        ["FLOOR"] = (1, 1, "one value"),
        ["CEIL"] = (1, 1, "one value"),
        ["ABS"] = (1, 1, "one value"),
        ["IF"] = (3, 3, "a condition, a value if true and a value if false"),
    };

    internal abstract record Node;
    private sealed record Num(decimal Value) : Node;
    private sealed record Name(string Id) : Node;
    private sealed record Negate(Node Inner) : Node;
    private sealed record Binary(string Op, Node Left, Node Right) : Node;
    private sealed record Call(string Function, IReadOnlyList<Node> Args) : Node;

    /// <summary>A parsed formula with the names it uses.</summary>
    public sealed class Parsed
    {
        private readonly Node _root;

        internal Parsed(Node root, IReadOnlySet<string> names)
        {
            _root = root;
            Names = names;
        }

        /// <summary>The names the formula uses, upper case.</summary>
        public IReadOnlySet<string> Names { get; }

        /// <summary>The value for the given names (a missing name is 0); 0 when the arithmetic overflows.</summary>
        public decimal Evaluate(IReadOnlyDictionary<string, decimal> values)
        {
            try { return Eval(_root, values); }
            catch (OverflowException) { return 0m; }
        }
    }

    /// <summary>Reads a formula; throws <see cref="PayFormulaException"/> with a message for the user.</summary>
    public static Parsed Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new PayFormulaException(PayFormulaMessages.EnterFormula);
        if (text.Length > PayFormulaLimits.MaxLength)
            throw new PayFormulaException(string.Format(PayFormulaMessages.TooLongFormat, PayFormulaLimits.MaxLength));
        var parser = new Parser(Tokenize(text));
        var root = parser.Expression();
        if (!parser.AtEnd) throw new PayFormulaException(string.Format(PayFormulaMessages.NearFormat, parser.Current.Text));
        return new Parsed(root, parser.Names);
    }

    /// <summary>Why a formula cannot be used where <paramref name="known"/> are the names available; null when it can.</summary>
    public static string? Problem(string? text, IEnumerable<string> known, bool isDeduction, string? ownCode = null)
    {
        Parsed parsed;
        try { parsed = Parse(text); }
        catch (PayFormulaException e) { return e.Message; }
        if (ownCode != null && parsed.Names.Contains(ownCode.ToUpperInvariant()))
            return string.Format(PayFormulaMessages.OwnCodeFormat, ownCode.ToUpperInvariant());
        var allowed = new HashSet<string>(known.Select(k => k.ToUpperInvariant()));
        var unknown = parsed.Names.Where(n => !allowed.Contains(n)).OrderBy(n => n).FirstOrDefault();
        return unknown == null ? null : string.Format(PayFormulaMessages.UnknownNameFormat, unknown, isDeduction ? PayFormulaMessages.GrossName : string.Empty);
    }

    /// <summary>The value of a formula; 0 when it cannot be read (payroll never fails on one).</summary>
    public static decimal Evaluate(string? text, IReadOnlyDictionary<string, decimal> values)
    {
        try { return Parse(text).Evaluate(values); }
        catch (PayFormulaException) { return 0m; }
    }

    /// <summary>A structure line as the order check sees it.</summary>
    public sealed record Line(string? Code, ComponentType Type, CalculationType Calculation, string? Formula);

    /// <summary>
    /// The formula problems of a structure's lines, by index. Payroll works out fixed and % of basic earnings, then formula
    /// earnings in order, then % of gross earnings, then GROSS, then the other deductions and formula deductions in order;
    /// a formula may use what was worked out before it.
    /// </summary>
    public static IReadOnlyList<(int Index, string Message)> StructureProblems(IReadOnlyList<Line> lines)
    {
        var problems = new List<(int, string)>();
        string Code(Line l) => (l.Code ?? string.Empty).Trim().ToUpperInvariant();
        var known = new HashSet<string>(AlwaysKnown);
        foreach (var l in lines.Where(l => l.Type == ComponentType.Earning && l.Calculation is CalculationType.Fixed or CalculationType.PercentageOfBasic))
            known.Add(Code(l));
        for (var i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            if (l.Type != ComponentType.Earning || l.Calculation != CalculationType.Formula) continue;
            var p = Problem(l.Formula, known, false, Code(l));
            if (p != null) problems.Add((i, p));
            known.Add(Code(l));
        }

        foreach (var l in lines.Where(l => l.Type == ComponentType.Earning)) known.Add(Code(l));
        known.UnionWith(DeductionOnly);
        foreach (var l in lines.Where(l => l.Type == ComponentType.Deduction && l.Calculation != CalculationType.Formula)) known.Add(Code(l));
        for (var i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            if (l.Type != ComponentType.Deduction || l.Calculation != CalculationType.Formula) continue;
            var p = Problem(l.Formula, known, true, Code(l));
            if (p != null) problems.Add((i, p));
            known.Add(Code(l));
        }

        return problems.OrderBy(p => p.Item1).ToList();
    }

    private sealed record Token(string Kind, string Text, decimal Number = 0m);

    private static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (char.IsDigit(c) || (c == '.' && i + 1 < text.Length && char.IsDigit(text[i + 1])))
            {
                var start = i;
                while (i < text.Length && (char.IsDigit(text[i]) || text[i] == '.')) i++;
                var raw = text[start..i];
                if (!decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n))
                    throw new PayFormulaException(string.Format(PayFormulaMessages.NearFormat, raw));
                tokens.Add(new Token("num", raw, n));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_')) i++;
                tokens.Add(new Token("id", text[start..i].ToUpperInvariant()));
                continue;
            }

            var two = i + 1 < text.Length ? text.Substring(i, 2) : string.Empty;
            if (two is ">=" or "<=" or "==" or "<>" or "!=")
            {
                tokens.Add(new Token("op", two == "==" ? "=" : two == "!=" ? "<>" : two));
                i += 2;
                continue;
            }

            if ("+-*/(),<>=".Contains(c))
            {
                tokens.Add(new Token("op", c.ToString()));
                i++;
                continue;
            }

            throw new PayFormulaException(string.Format(PayFormulaMessages.NearFormat, c));
        }

        return tokens;
    }

    private sealed class Parser(List<Token> tokens)
    {
        private int _at;

        public HashSet<string> Names { get; } = new();

        public bool AtEnd => _at >= tokens.Count;

        public Token Current => AtEnd ? throw new PayFormulaException(PayFormulaMessages.Incomplete) : tokens[_at];

        private bool Is(string text) => !AtEnd && tokens[_at].Kind == "op" && tokens[_at].Text == text;

        private void Expect(string text)
        {
            if (!Is(text)) throw AtEnd ? new PayFormulaException(PayFormulaMessages.Incomplete) : new PayFormulaException(string.Format(PayFormulaMessages.NearFormat, Current.Text));
            _at++;
        }

        public Node Expression()
        {
            var left = Additive();
            foreach (var op in new[] { ">=", "<=", "<>", ">", "<", "=" })
            {
                if (!Is(op)) continue;
                _at++;
                return new Binary(op, left, Additive());
            }

            return left;
        }

        private Node Additive()
        {
            var left = Term();
            while (Is("+") || Is("-"))
            {
                var op = tokens[_at++].Text;
                left = new Binary(op, left, Term());
            }

            return left;
        }

        private Node Term()
        {
            var left = Unary();
            while (Is("*") || Is("/"))
            {
                var op = tokens[_at++].Text;
                left = new Binary(op, left, Unary());
            }

            return left;
        }

        private Node Unary()
        {
            if (Is("-")) { _at++; return new Negate(Unary()); }
            if (Is("+")) { _at++; return Unary(); }
            return Primary();
        }

        private Node Primary()
        {
            var t = Current;
            if (t.Kind == "num") { _at++; return new Num(t.Number); }
            if (Is("("))
            {
                _at++;
                var inner = Expression();
                Expect(")");
                return inner;
            }

            if (t.Kind != "id") throw new PayFormulaException(string.Format(PayFormulaMessages.NearFormat, t.Text));
            _at++;
            if (!Is("("))
            {
                Names.Add(t.Text);
                return new Name(t.Text);
            }

            if (!Functions.TryGetValue(t.Text, out var f)) throw new PayFormulaException(string.Format(PayFormulaMessages.UnknownFunctionFormat, t.Text));
            _at++;
            var args = new List<Node>();
            if (!Is(")"))
            {
                args.Add(Expression());
                while (Is(",")) { _at++; args.Add(Expression()); }
            }

            Expect(")");
            if (args.Count < f.Min || args.Count > f.Max) throw new PayFormulaException(string.Format(PayFormulaMessages.ArgumentsFormat, t.Text, f.Takes));
            return new Call(t.Text, args);
        }
    }

    private static decimal Eval(Node node, IReadOnlyDictionary<string, decimal> values) => node switch
    {
        Num n => n.Value,
        Name n => values.TryGetValue(n.Id, out var v) ? v : 0m,
        Negate n => -Eval(n.Inner, values),
        Binary b => Apply(b.Op, Eval(b.Left, values), Eval(b.Right, values)),
        Call c => Function(c, values),
        _ => 0m
    };

    private static decimal Apply(string op, decimal l, decimal r) => op switch
    {
        "+" => l + r,
        "-" => l - r,
        "*" => l * r,
        "/" => r == 0m ? 0m : l / r,
        ">" => l > r ? 1m : 0m,
        "<" => l < r ? 1m : 0m,
        ">=" => l >= r ? 1m : 0m,
        "<=" => l <= r ? 1m : 0m,
        "=" => l == r ? 1m : 0m,
        "<>" => l != r ? 1m : 0m,
        _ => 0m
    };

    private static decimal Function(Call c, IReadOnlyDictionary<string, decimal> values)
    {
        if (c.Function == "IF") return Eval(c.Args[0], values) != 0m ? Eval(c.Args[1], values) : Eval(c.Args[2], values);
        var args = c.Args.Select(a => Eval(a, values)).ToList();
        return c.Function switch
        {
            "MIN" => args.Min(),
            "MAX" => args.Max(),
            "ROUND" => Math.Round(args[0], args.Count > 1 ? (int)Math.Clamp(Math.Truncate(args[1]), 0m, 4m) : 0, MidpointRounding.AwayFromZero),
            "FLOOR" => Math.Floor(args[0]),
            "CEIL" => Math.Ceiling(args[0]),
            "ABS" => Math.Abs(args[0]),
            _ => 0m
        };
    }
}
