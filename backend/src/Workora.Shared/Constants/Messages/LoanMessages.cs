namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for loan.</summary>
public static class LoanMessages
{
    public const string Applied = "Loan application submitted successfully.";
    public const string LoanWithdrawn = "Loan request withdrawn.";
    public const string OnlyPendingLoanCanBeWithdrawn = "Only a loan request still waiting for HR or finance can be withdrawn.";
    public const string LoanNotFound = "Loan request not found.";
    public const string Approved = "Loan approved and EMI schedule generated successfully.";
    public const string Rejected = "Loan application rejected.";
    public const string NotFound = "Loan record not found.";
    public const string RequestAlreadyPending = "You already have a loan request waiting for approval.";
    public const string NotPending = "Only pending loan requests can be approved or rejected.";
    public const string SentToFinance = "Sent to finance for approval.";
    public const string OnlyFinanceApproves = "Finance approves loans after HR has checked them.";
    public const string OnlyFinanceCloses = "Finance closes loans early.";
    public const string OnlyHrSendsOn = "HR checks loan requests and sends them to finance.";
    public const string NotWaitingForHr = "This request is no longer waiting for HR.";
    public const string WaitingForHrFirst = "HR checks this request first. Finance can approve it once HR sends it on.";
    public const string WaitingForFinance = "HR has sent this request to finance. Only finance can decide it now.";
    public const string NoteTooLong = "Keep the note under 500 characters.";
    public const string YouCannotApplyAfterLeavingCompany = "You cannot apply after leaving the company.";
    public const string ChoosePayoutDate = "Choose a payout date.";
    public const string PayOutWithinSixMonthsOf = "Pay out within six months of the request.";
    public const string ChooseLoanType = "Choose a loan type.";
    public const string EnterAmountYouNeed = "Enter the amount you need.";
    public const string MostYouCanAskForFormat = "The most you can ask for is {0}.";
    public const string RepayOverMonthsFormat = "Repay over 1 to {0} months.";
    public const string SayWhatLoanIsFor = "Say what the loan is for.";
    public const string ChooseWhenMoneyIsPaidOut = "Choose when the money is paid out.";
    public const string GiveReason = "Give a reason.";
    public const string LoanPrincipalAmountMustBeGreater = "Loan principal amount must be greater than zero.";
    public const string TenureMonthsMustBeAtLeast = "Tenure months must be at least 1.";
    public const string CannotApproveLoanInStatusFormat = "Cannot approve a loan in {0} status.";
    public const string CannotRejectLoanInStatusFormat = "Cannot reject a loan in {0} status.";
    public const string CannotSettleLoanInStatusFormat = "Cannot close a loan in {0} status.";
    public const string PaidOff = "Loan paid off and closed. No more instalments will be deducted.";
    public const string WrittenOff = "Loan written off and closed. No more instalments will be deducted.";
    public const string CannotSettleOwn = "You cannot close your own loan.";
    public const string NotActive = "Only active loans can be closed early.";
    public const string NotInThisCompany = "Switch to the loan's company to close it.";
    public const string ChooseHowClosed = "Choose whether the loan was paid off or written off.";
    public const string ChooseClosingDate = "Choose the day it was settled.";
    public const string SettleBetweenFormat = "Choose a day from the payout date ({0}) to today.";
    public const string SayHowSettled = "Say how it was settled.";
    public const string ClosureNoteTooLongFormat = "Keep the note under {0} characters.";
}
