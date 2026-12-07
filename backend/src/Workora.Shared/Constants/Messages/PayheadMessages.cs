namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of payheads.</summary>
public static class PayheadMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "Payhead not found.";
    public const string Listed = "Payheads loaded.";
    public const string Created = "Payhead added.";
    public const string Updated = "Payhead saved.";
    public const string Deleted = "Payhead removed.";
    public const string Activated = "Payhead can be used again.";
    public const string Deactivated = "Payhead is no longer offered for new structures.";
    public const string DefaultsAddedFormat = "{0} usual payheads added.";
    public const string DefaultsAlreadyThere = "The usual payheads are already there.";
    public const string EnterCode = "Enter a code.";
    public const string CodeTooLong = "Use at most 20 characters for the code.";
    public const string CodeCharacters = "Use letters, numbers and underscores only.";
    public const string BasicReserved = "BASIC is the basic salary itself; use another code.";
    public const string CodeTakenFormat = "The code {0} is already used by {1}.";
    public const string EnterName = "Enter a name.";
    public const string NameTooLong = "Use at most 100 characters for the name.";
    public const string NameTakenFormat = "{0} is already a payhead.";
    public const string ChooseType = "Choose earning or deduction.";
    public const string ChooseCategory = "Choose a category.";
    public const string ChooseCalculation = "Choose how it is worked out.";
    public const string ZeroOrMore = "Enter 0 or more.";
    public const string AmountTooLarge = "The amount is too large.";
    public const string PercentTooLarge = "A percentage cannot be more than 100.";
    public const string StatutoryIsDeductionFormat = "{0} is read by compliance returns as a deduction; make it a deduction.";
    public const string ReimbursementIsEarning = "A reimbursement is paid to the employee; make it an earning.";

    /// <summary>A reimbursement is not wages.</summary>
    public const string ReimbursementNotWages = "A reimbursement is not wages; it cannot count towards PF or ESI.";
    public const string CodeInUseFormat = "The code is used in {0} salary structure(s); it cannot change. Add a new payhead instead.";
    public const string InUseFormat = "{0} is used in {1} salary structure(s). Stop using it instead of removing it.";
    public const string ValidIdRequired = "A valid payhead is required.";
}
