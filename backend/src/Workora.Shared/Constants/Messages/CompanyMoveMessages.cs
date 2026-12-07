namespace Workora.Shared.Constants.Messages;

/// <summary>Messages of moving an employee to another company.</summary>
public static class CompanyMoveMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string Retrieved = "Move options retrieved.";
    public const string RecordsRetrieved = "Employment records retrieved.";
    public const string EmployeeNotFound = "Employee not found.";
    public const string Moved = "{0} has moved to {1} as {2}.";
    public const string NotInActiveCompany = "Open the employee in their own company to move them.";
    public const string NoOtherCompany = "You have no other company to move people to.";
    public const string ChooseCompany = "Choose the company to move to.";
    public const string CompanyNotAllowed = "Choose another company of your organization that you can use.";
    public const string ChooseDate = "Choose the date they start in the new company.";
    public const string ChooseDepartment = "Choose a department.";
    public const string ChooseDesignation = "Choose a designation.";
    public const string ChooseBranch = "Choose a branch.";
    public const string EnterReason = "Say why they move.";
    public const string TooLongFormat = "Use at most {0} characters.";
    public const string DepartmentNotThere = "Choose a department of the new company.";
    public const string BranchNotThere = "Choose a branch of the new company.";
    public const string DesignationNotThere = "Choose a designation of the chosen department.";
    public const string ManagerNotThere = "Choose a manager who works in the new company.";
    public const string StructureNotThere = "Choose a salary structure of the new company.";
    public const string SalaryBoth = "Give both the salary structure and the monthly basic, or neither.";
    public const string SalaryPositive = "The monthly basic must be above 0.";
    public const string AfterJoiningFormat = "The move date must be after they joined on {0}.";
    public const string TooFarBackFormat = "The move date can be at most {0} days ago.";
    public const string TooFarAheadFormat = "The move date can be at most {0} days ahead.";
    public const string PayrollApprovedFormat = "Payroll for {0} is already approved in {1}. Choose a date in a later month.";
    public const string AlreadyLeftFormat = "{0} has already left the company.";
    public const string OpenLoansFormat = "{0} open loan(s) or advance(s): settle or close them first.";
    public const string AssetsOutFormat = "{0} asset(s) are still with the employee: record their return first.";
    public const string OpenExit = "An exit is in progress: complete or withdraw it first.";
    public const string OpenRevision = "A salary revision is waiting for a decision: decide or withdraw it first.";
    public const string DirectReportsFormat = "{0} people report to them: give them another manager first.";
    public const string NotOwn = "You cannot move yourself.";
    public const string Blocked = "This employee cannot move yet.";
    public const string ContinuedElsewhere = "This person moved to another company and has a newer record there. Rehire them from that record.";
    public const string MovedReasonFormat = "Moved to {0}: {1}";
    public const string MovedInNotesFormat = "From {0} ({1}): {2}";
}
