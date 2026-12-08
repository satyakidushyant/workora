namespace Workora.Application.Features.Payroll.Common;

/// <summary>Writes an amount in words the Indian way (lakh and crore), for net pay on a payslip.</summary>
public static class AmountInWords
{
    private static readonly string[] Ones =
    {
        "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen",
        "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
    };

    private static readonly string[] Tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

    /// <summary>"Rupees Forty-Two Thousand Three Hundred and Fifty Paise Only"; null for an amount below zero.</summary>
    public static string? Rupees(decimal amount)
    {
        if (amount < 0) return null;
        var rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        var rupees = (long)Math.Floor(rounded);
        var paise = (int)((rounded - rupees) * 100);
        var text = "Rupees " + Words(rupees);
        if (paise > 0) text += " and " + Words(paise) + " Paise";
        return text + " Only";
    }

    /// <summary>A whole number in words with crore, lakh, thousand and hundred.</summary>
    public static string Words(long number)
    {
        if (number == 0) return Ones[0];
        var parts = new List<string>();
        void Add(long value, string unit)
        {
            if (value > 0) parts.Add(Below1000(value) + (unit.Length > 0 ? " " + unit : ""));
        }

        var crore = number / 10_000_000;
        if (crore > 0) parts.Add(Words(crore) + " Crore");
        number %= 10_000_000;
        Add(number / 100_000, "Lakh");
        number %= 100_000;
        Add(number / 1000, "Thousand");
        number %= 1000;
        Add(number, "");
        return string.Join(" ", parts);
    }

    private static string Below1000(long n)
    {
        var hundreds = n / 100;
        var rest = n % 100;
        var text = hundreds > 0 ? Ones[hundreds] + " Hundred" : "";
        if (rest == 0) return text;
        var tail = rest < 20 ? Ones[rest] : Tens[rest / 10] + (rest % 10 > 0 ? "-" + Ones[rest % 10] : "");
        return text.Length > 0 ? text + " " + tail : tail;
    }
}
