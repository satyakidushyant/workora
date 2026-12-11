namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for spreadsheet imports.</summary>
public static class ImportMessages
{
    public const string ChooseAFile = "Choose a file to upload.";
    public const string UseXlsxOrCsv = "Upload an Excel (.xlsx) or CSV (.csv) file.";
    public const string FileIsEmpty = "The file is empty.";
    public const string FileCouldNotBeRead = "The file could not be read. Save it as .xlsx or .csv and try again.";
    public const string FileTooLargeFormat = "The file is larger than {0} MB.";
    public const string NoRows = "The file has no employees under the header row.";
    public const string TooManyRowsFormat = "The file has {0} employees; import at most {1} at a time.";
    public const string MissingColumnsFormat = "The file is missing these columns: {0}. Download the template to see them all.";
    public const string ChooseACompany = "Choose a company first.";
    public const string Required = "Required.";
    public const string TooLongFormat = "At most {0} characters.";
    public const string NotADate = "Use a date such as 2026-04-01 or 01/04/2026 (day first).";
    public const string UseOneOfFormat = "Use one of: {0}.";
    public const string AlsoOnRowFormat = "Also on row {0}.";
    public const string BranchNotFound = "No branch in this company has this name or code.";
    public const string DepartmentNotFound = "No department in this company has this name or code.";
    public const string DesignationNotFound = "This department has no designation with this title.";
    public const string ManagerNotFound = "No employee in this company has this email.";
    public const string RowsHaveProblemsFormat = "{0} of {1} rows have problems. Fix them in the file and upload it again.";
    public const string ImportedFormat = "{0} employees imported.";
}
