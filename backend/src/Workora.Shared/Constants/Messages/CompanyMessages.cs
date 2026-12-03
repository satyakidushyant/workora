namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for company.</summary>
public static class CompanyMessages
{
    public const string Updated = "Company updated successfully.";
    public const string NotFound = "Company not found.";
    public const string SelectOrganizationFirst = "Select an organization first.";
    public const string CompanyWithCodeAlreadyExistsInFormat = "A company with code {0} already exists in this organization.";
    public const string CompanyCreated = "Company created.";
    public const string CompanyCodeMayContainOnlyLetters = "Company code may contain only letters, digits, '-' and '_'.";
    public const string CompanyNameIsRequired = "Company name is required.";
    public const string CompanyNameMustNotExceed200 = "Company name must not exceed 200 characters.";
    public const string FiscalYearStartMonthMustBe = "Fiscal year start month must be between 1 and 12.";
    public const string CurrencyIsRequired = "Currency is required.";
    public const string CurrencyCodeMustNotExceed10 = "Currency code must not exceed 10 characters.";
    public const string InvalidEmailFormat = "Invalid email format.";
    public const string LogoURLIsRequired = "Logo URL is required.";
    public const string LogoURLMustNotExceed500 = "Logo URL must not exceed 500 characters.";
}
