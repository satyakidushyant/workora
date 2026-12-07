namespace Workora.Shared.Constants.Messages;

/// <summary>Texts about pay formulas.</summary>
public static class PayFormulaMessages
{
    public const string EnterFormula = "Enter the formula.";
    public const string TooLongFormat = "Use at most {0} characters.";
    public const string NearFormat = "Check the formula near \"{0}\".";
    public const string Incomplete = "The formula is not complete.";
    public const string UnknownFunctionFormat = "{0} is not a function here. Use MIN, MAX, ROUND, FLOOR, CEIL, ABS or IF.";
    public const string ArgumentsFormat = "{0} takes {1}.";
    public const string UnknownNameFormat = "{0} is not known here. Use BASIC, MONTHLY_BASIC, PAID_DAYS, MONTH_DAYS{1} or the code of a line worked out before this one.";
    public const string GrossName = ", GROSS, PF_WAGES, ESI_WAGES (deductions only)";
    public const string OwnCodeFormat = "A formula cannot use its own code {0}.";
    public const string EnterBasic = "Enter a monthly basic above 0.";
    public const string Previewed = "Pay worked out.";
}
