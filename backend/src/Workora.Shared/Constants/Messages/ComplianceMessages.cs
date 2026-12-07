namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for compliance.</summary>
public static class ComplianceMessages
{
    public const string TaxDeclarationSubmitted = "Tax declaration submitted successfully.";
    public const string EpfEcrGenerated = "EPF ECR text file generated successfully.";
    public const string EsicReturnGenerated = "ESIC monthly return generated successfully.";
    public const string PtReturnGenerated = "PT monthly return generated successfully.";
    public const string TaxDeclarationNotFound = "Tax declaration not found.";
    public const string TaxDeclarationLocked = "This declaration has been verified and can no longer be changed.";
    public const string TaxDeclarationVerified = "Tax declaration verified.";
    public const string TaxDeclarationRejected = "Tax declaration sent back to the employee.";
    public const string TaxDeclarationNotPendingReview = "Only submitted declarations can be reviewed.";
    public const string StatutoryPayrollNotApproved = "Approve the payroll for this month before generating returns.";
    public const string StatutoryNothingToFile = "Nobody in this month's payroll has this contribution.";
    public const string StatutoryMissingUan = "Some employees have no UAN. Add it on their profile first.";
    public const string StatutoryMissingEsicNumber = "Some employees have no ESIC number. Add it on their profile first.";
    public const string ChooseFinancialYear = "Choose a financial year.";
    public const string YouCanDeclareForThisFinancial = "You can declare for this financial year or the next one.";
    public const string ChooseMonth = "Choose a month.";
    public const string ChooseYear = "Choose a year.";
    public const string ChooseDate = "Choose a date between 2000 and 2100.";
    public const string BonusRateRange = "The bonus rate must be from 8.33% to 20%.";
    public const string KeepCommentUnder500Characters = "Keep the comment under 500 characters.";
    public const string AddCommentExplainingWhatEmployeeNeeds = "Add a comment explaining what the employee needs to fix.";
    public const string ChooseTaxRegime = "Choose a tax regime.";
    public const string Section80CCanBeFrom0 = "Section 80C can be from 0 to 1,50,000.";
    public const string Section80DCanBeFrom0 = "Section 80D can be from 0 to 1,00,000.";
    public const string HomeLoanInterestCanBeFrom = "Home loan interest can be from 0 to 2,00,000.";
    public const string EnterRentYouPayInYear = "Enter the rent you pay in the year.";
    public const string EnterValidAmount = "Enter a valid amount.";
}
