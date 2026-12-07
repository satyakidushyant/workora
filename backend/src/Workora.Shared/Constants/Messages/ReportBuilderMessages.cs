namespace Workora.Shared.Constants.Messages;

/// <summary>Texts of the report builder (FR-36.3).</summary>
public static class ReportBuilderMessages
{
    public const string OptionsListed = "Report builder options listed.";
    public const string Ran = "Report ready.";
    public const string Saved = "Report saved.";
    public const string Deleted = "Report deleted.";
    public const string CheckReport = "Check the report.";
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "The saved report was not found.";
    public const string NotYours = "Only the person who saved this report can change or delete it.";

    public const string ChooseDataset = "Choose what to report on.";
    public const string PayrollNotAllowed = "Payslips are shown only to people who can see payroll for the whole company.";
    public const string ChooseColumns = "Choose at least one column.";
    public const string UnknownColumnFormat = "{0} is not a column of this report.";
    public const string ChooseFrom = "Choose the first day.";
    public const string ChooseTo = "Choose the last day.";
    public const string ToBeforeFrom = "The last day cannot be before the first.";
    public const string AtMostDaysFormat = "Choose at most {0} days.";
    public const string AtMostFiltersFormat = "Use at most {0} filters.";
    public const string FilterNotForTypeFormat = "\"{0}\" cannot be used with {1}.";
    public const string EnterValue = "Enter a value.";
    public const string EnterNumber = "Enter a number.";
    public const string EnterDate = "Enter a date.";
    public const string GroupByText = "Group by a column that is not a number.";
    public const string SortByShown = "Sort by one of the columns shown.";
    public const string TooManyRowsFormat = "This report has more than {0} rows. Choose a shorter period.";
    public const string EnterName = "Enter a name.";
    public const string NameTooLongFormat = "Use at most {0} characters.";
    public const string NameTakenFormat = "You already have a report called \"{0}\".";

    // Data sets
    public const string Employees = "Employees";
    public const string EmployeesNote = "Everyone in the company, with where they work and their dates.";
    public const string Leave = "Leave requests";
    public const string LeaveNote = "Leave requests starting in the period.";
    public const string Attendance = "Attendance";
    public const string AttendanceNote = "Each day's attendance in the period.";
    public const string Overtime = "Overtime";
    public const string OvertimeNote = "Overtime requests for days in the period.";
    public const string Payslips = "Payslips";
    public const string PayslipsNote = "Payslips of approved payroll for months in the period.";

    // Columns
    public const string Code = "Employee code";
    public const string Name = "Name";
    public const string Company = "Company";
    public const string Department = "Department";
    public const string Designation = "Designation";
    public const string Branch = "Branch";
    public const string Manager = "Manager";
    public const string Gender = "Gender";
    public const string EmploymentType = "Employment type";
    public const string Status = "Status";
    public const string HireDate = "Joined";
    public const string LeavingDate = "Left";
    public const string YearsOfService = "Years of service";
    public const string LeaveType = "Leave type";
    public const string From = "From";
    public const string To = "To";
    public const string Days = "Days";
    public const string AppliedOn = "Applied on";
    public const string Date = "Date";
    public const string CheckIn = "Check-in";
    public const string CheckOut = "Check-out";
    public const string HoursWorked = "Hours worked";
    public const string OvertimeHours = "Overtime hours";
    public const string Start = "Start";
    public const string End = "End";
    public const string Hours = "Hours";
    public const string PaidAmount = "Paid";
    public const string Month = "Month";
    public const string PaidDays = "Paid days";
    public const string LopDays = "Loss-of-pay days";
    public const string Gross = "Gross";
    public const string Deductions = "Deductions";
    public const string Net = "Net pay";
    public const string Rows = "Rows";
    public const string TotalFormat = "Total {0}";
    public const string Blank = "(blank)";

    // Statuses
    public const string WaitingForManager = "Waiting for manager";
    public const string WaitingForHr = "Waiting for HR";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
    public const string Present = "Present";
    public const string Late = "Late";
    public const string HalfDay = "Half day";
    public const string Absent = "Absent";
    public const string OnLeave = "On leave";
    public const string Holiday = "Holiday";
    public const string WeeklyOff = "Weekly off";

    // The Excel file
    public const string Report = "Report";
    public const string Data = "Data";
    public const string Period = "Period";
    public const string Filters = "Filters";
    public const string GroupedBy = "Grouped by";
    public const string None = "None";
    public const string FileNameFormat = "{0}_{1}.xlsx";
}
