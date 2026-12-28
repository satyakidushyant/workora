namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for employee.</summary>
public static class EmployeeMessages
{
    public const string NoEmployeeLinkedToUser = "No employee record is linked to this user account.";
    public const string Created = "Employee onboarded successfully.";
    public const string Updated = "Employee profile updated successfully.";
    public const string Transferred = "Employee transferred successfully.";
    public const string Terminated = "Employee offboarded/terminated successfully.";
    public const string Reactivated = "Employee reactivated successfully.";
    public const string EmergencyContactsUpdated = "Emergency contacts updated successfully.";
    public const string BankDetailsUpdated = "Bank details updated successfully.";
    public const string EnterPasswordForBankDetails = "Enter your password to change bank details.";
    public const string BankAccountNotFound = "This bank account no longer exists. Refresh the page and try again.";
    public const string ChooseAnotherPrimaryAccount = "Salary is paid to this account. To change that, make another account the primary one.";
    public const string PasswordNotCorrect = "That password is not correct.";
    public const string NotFound = "Employee not found.";
    public const string EmailAlreadyExists = "An employee with this email already exists.";
    public const string NationalIdAlreadyExists = "An employee with this national ID already exists.";
    public const string OnlyActiveEmployeesCanBePromoted = "Only active employees can be promoted.";
    public const string AlreadyAtDesignation = "Employee is already at the target designation.";
    public const string CannotBeOwnManager = "An employee cannot be their own manager.";
    public const string EmployeesBulkImported = "Employees imported successfully.";
    public const string StatutoryIdsUpdated = "Statutory numbers saved.";
    public const string PanAlreadyUsed = "Another employee already has this PAN.";
    public const string UanAlreadyUsed = "Another employee already has this UAN.";
    public const string EsicNumberAlreadyUsed = "Another employee already has this ESIC number.";
    public const string BranchAndDepartmentMustBelongTo = "The branch and the department must belong to the same company.";
    public const string ChooseDesignationInEmployeesDepartmentOr = "Choose a designation in the employee's department, or transfer the employee instead.";
    public const string DepartmentAndBranchMustBelongTo = "The department and branch must belong to the employee's company.";
    public const string ThisEmployeeHasAlreadyLeftCompany = "This employee has already left the company.";
    public const string LastWorkingDayCannotBeBefore = "The last working day cannot be before the hire date.";
    public const string EmployeeBulkImportListCannotBe = "Employee bulk import list cannot be empty.";
    public const string FirstNameIsRequired = "First name is required.";
    public const string LastNameIsRequired = "Last name is required.";
    public const string ValidEmailIsRequired = "Valid email is required.";
    public const string NationalIDIsRequired = "National ID is required.";
    public const string ValidDepartmentIDIsRequired = "Valid department ID is required.";
    public const string ValidDesignationIDIsRequired = "Valid designation ID is required.";
    public const string ValidBranchIDIsRequired = "Valid branch ID is required.";
    public const string EmployeeMustBeAtLeast18 = "Employee must be at least 18 years old at the time of hire.";
    public const string ValidEmployeeIDIsRequired = "Valid employee ID is required.";
    public const string ValidNewDesignationIDIsRequired = "Valid new designation ID is required.";
    public const string SalaryMustBeGreaterThanZero = "Salary must be greater than zero if provided.";
    public const string RemarksCannotExceed500Characters = "Remarks cannot exceed 500 characters.";
    public const string PANIs10CharactersLikeAbcde1234f = "PAN is 10 characters, like ABCDE1234F.";
    public const string UANIs12Digits = "UAN is 12 digits.";
    public const string ESICNumberIs10DigitsOr = "ESIC number is 10 digits (or the 17-digit insurance number).";
    public const string PhoneMustBe20CharactersOr = "Phone must be 20 characters or fewer.";
    public const string EnterValidPhoneNumber = "Enter a valid phone number.";
    public const string AddressMustBe500CharactersOr = "Address must be 500 characters or fewer.";
    public const string BankNameIsRequired = "Bank name is required.";
    public const string AccountNumberIsRequired = "Account number is required.";
    public const string AccountHolderNameIsRequired = "Account holder name is required.";
    public const string ContactNameIsRequired = "Contact name is required.";
    public const string RelationshipIsRequired = "Relationship is required.";
    public const string PhoneNumberIsRequired = "Phone number is required.";
}
