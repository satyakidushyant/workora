namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for payroll.</summary>
public static class PayrollMessages
{
    public const string PayslipFilesNotAvailableInSupport = "Payslip files are not available in support mode without access to sensitive data.";
    public const string SalaryStructureCreated = "Salary structure created successfully.";
    public const string SalaryStructureUpdated = "Salary structure updated successfully.";
    public const string SalaryStructureAssigned = "Salary structure assigned to employee successfully.";
    public const string SalaryStructureNotFound = "Salary structure not found.";
    public const string SalaryStructureNotAssigned = "No active salary structure assigned to this employee.";
    public const string RunCalculated = "Payroll run computed successfully.";
    public const string RunCreated = "Payroll run generated successfully.";
    public const string RunApproved = "Payroll run approved successfully.";
    public const string RunDisbursed = "Payroll run disbursed successfully.";
    public const string RunNotFound = "Payroll run not found.";
    public const string PayslipNotFound = "Payslip not found.";
    public const string PayslipRetrieved = "Employee payslip retrieved successfully.";
    public const string PayslipsOnlyWhenApproved = "Payslips can be downloaded once the run is approved.";
    public const string DisbursementFileGenerated = "Bank disbursement payment file generated successfully.";
    public const string RunMustBeCalculatedToApprove = "Only calculated payroll runs can be approved.";
    public const string RunMustBeApprovedToDisburse = "Only approved payroll runs can be disbursed.";
    public const string ThisPayrollHasNoPayslipsAssign = "This payroll has no payslips. Assign salaries and calculate it again.";
    public const string OvertimeLoansOrExpenseClaimsChanged = "Salaries, overtime, loans or expense claims changed since this payroll was calculated. Calculate it again.";
    public const string SalaryCannotStartBeforeJoiningDateFormat = "The salary cannot start before the joining date ({0:dd MMM yyyy}).";
    public const string PaidPayrollCannotBeCancelled = "A paid payroll cannot be cancelled.";

    /// <summary>The month is in a closed financial year; {0} is its name.</summary>
    public const string FinancialYearClosedFormat = "{0} is closed, so its payroll cannot change. Reopen the year first.";
    public const string ThisPayrollIsAlreadyCancelled = "This payroll is already cancelled.";
    public const string PayrollRunCancelled = "Payroll run cancelled.";
    public const string PayrollForThisMonthHasAlready = "Payroll for this month has already been paid.";
    public const string PayrollForThisMonthIsAlready = "Payroll for this month is already approved. Cancel it first to run it again.";
    public const string ApprovePayrollBeforeDownloadingBankFile = "Approve the payroll before downloading the bank file.";
    public const string EmployeeSalaryStructureRevisionHistoryRetrieved = "Employee salary structure revision history retrieved successfully.";
    public const string ThisPayrollHasAlreadyBeenPaid = "This payroll has already been paid.";
    public const string ThisPayrollIsApprovedCancelIt = "This payroll is approved. Cancel it before calculating it again.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string ValidEmployeeIDIsRequired = "Valid employee ID is required.";
    public const string ChooseSalaryStructure = "Choose a salary structure.";
    public const string EnterMonthlyBasicSalaryAboveZero = "Enter a monthly basic salary above zero.";
    public const string EnterSmallerAmount = "Enter a smaller amount.";
    public const string EndDateMustBeOnOr = "The end date must be on or after the start date.";
    public const string ValidCompanyIDIsRequired = "Valid company ID is required.";
    public const string MonthMustBeBetween1And = "Month must be between 1 and 12.";
    public const string ValidYearIsRequired = "Valid year is required.";
    public const string YouCannotRunPayrollForFuture = "You cannot run payroll for a future month.";
    public const string EnterName = "Enter a name.";
    public const string ComponentsAreRequired = "Components are required.";
    public const string TwoComponentsUseSameCode = "Two components use the same code.";
    public const string ValidPayrollRunIDIsRequired = "Valid payroll run ID is required.";
    public const string EnterCode = "Enter a code.";
    public const string UseLettersNumbersAndUnderscoresOnly = "Use letters, numbers and underscores only.";
    public const string BasicIsUsedForBasicSalary = "BASIC is used for the basic salary. Choose another code.";
    public const string ChooseEarningOrDeduction = "Choose earning or deduction.";
    public const string ChooseHowItIsWorkedOut = "Choose how it is worked out.";
    public const string EnterZeroOrMore = "Enter zero or more.";
    public const string PercentageCannotBeMoreThan100 = "A percentage cannot be more than 100.";
    public const string ValidStructureIDIsRequired = "Valid structure ID is required.";
    public const string OffCycleNeedsLockedRun = "An off-cycle run corrects a locked payroll: approve this month's payroll first.";
    public const string OffCycleRunCreated = "Off-cycle run added. Approve it to pay the adjustments.";
    public const string OffCycleIsNotRecalculated = "An off-cycle run is not recalculated. Cancel it and add a new one.";
    public const string CancelOffCycleRunsFirst = "This month has off-cycle runs. Cancel them before cancelling the payroll.";
    public const string ArrearsAlreadyPaid = "Salary arrears worked out against this month were already paid by a later payroll, so it cannot be cancelled.";
    public const string EnterTheReason = "Enter why the correction is made.";
    public const string AddAtLeastOneAdjustment = "Add at least one adjustment.";
    public const string TooManyAdjustments = "Add at most 500 adjustments.";
    public const string ChooseTheEmployee = "Choose the employee.";
    public const string EnterWhatTheAdjustmentIs = "Enter what the adjustment is.";
    public const string AmountMustBeMoreThanZero = "The amount must be more than zero.";
    public const string AmountIsTooLarge = "The amount is too large.";
    public const string EmployeeNotInCompany = "One of the employees is not in this company.";
    public const string NetPayBelowZeroFormat = "Recoveries for {0} are more than the amounts paid; net pay cannot be below zero.";
    public const string RunIsBusy = "Someone else is working on this company's payroll right now. Wait a moment and try again.";

    /// <summary>A company-wide run was asked for a month already run for the whole company; {0} is the month.</summary>
    public const string MonthRunForCompanyFormat =
        "{0} already has a payroll run for the whole company. Open it to calculate it again, or cancel it to start over.";

    /// <summary>A company-wide run was asked for a month run branch by branch; {0} is the month, {1} the branches.</summary>
    public const string MonthRunByBranchesFormat =
        "{0} is already run branch by branch ({1}). Run the remaining branches one by one, or cancel those runs to run the whole company.";

    /// <summary>A branch run was asked for a month run for the whole company; {0} is the month, {1} the branch.</summary>
    public const string MonthRunForCompanyNotBranchFormat =
        "{0} is already run for the whole company, so {1} cannot be run on its own. Cancel the company run to run branch by branch.";

    /// <summary>A branch run was asked for a branch that already has one; {0} is the month, {1} the branch.</summary>
    public const string BranchAlreadyRunFormat =
        "{0} already has a payroll run for {1}. Open it to calculate it again, or cancel it to start over.";

    /// <summary>The branch asked for is not an active branch of the company.</summary>
    public const string ChooseActiveBranch = "Choose an active branch of this company.";

    /// <summary>The branch id is not valid.</summary>
    public const string ValidBranchIdIsRequired = "Choose a branch, or leave it empty to run the whole company.";

    /// <summary>A branch run's name in notices; {0} is the month, {1} the branch.</summary>
    public const string RunOfBranchFormat = "{0} ({1})";

    /// <summary>The coverage of a month was read.</summary>
    public const string CoverageRetrieved = "Payroll coverage for the month retrieved.";
}
