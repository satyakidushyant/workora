namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for company.</summary>
public static class CompanyMessages
{
    public const string SignatoryNameRequired = "Enter the signatory's name.";
    public const string SignatoryDesignationRequired = "Enter the signatory's designation.";
    public const string SignatoryNameTooLong = "The signatory's name must not be longer than 150 characters.";
    public const string SignatoryDesignationTooLong = "The signatory's designation must not be longer than 100 characters.";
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
    public const string CinFormat = "CIN is 21 characters, like U72200MH2020PTC123456.";
    public const string PanFormat = "PAN is 10 characters, like ABCDE1234F.";
    public const string TanFormat = "TAN is 10 characters, like MUMA12345B.";
    public const string GstinFormat = "GSTIN is 15 characters, like 27ABCDE1234F1Z5.";
    public const string GstinPanMismatch = "Characters 3 to 12 of the GSTIN must be the company's PAN.";
    public const string GstinStateMismatchFormat = "This GSTIN is registered in another state: a company in {0} has a GSTIN starting with {1}.";
    public const string PfCodeFormat = "PF establishment code is 5 letters and up to 10 digits, like MHBAN0012345000.";
    public const string EsicCodeFormat = "ESIC employer code is 17 digits.";
    public const string PtNumberFormat = "PT registration number is up to 30 letters and digits.";
    public const string UnknownState = "Choose a state from the list.";
    public const string Deactivated = "Company deactivated.";
    public const string Reactivated = "Company reactivated.";
    public const string AlreadyInactive = "This company is already deactivated.";
    public const string AlreadyActive = "This company is already active.";
    public const string LastActiveCompany = "This is the organization's only active company. Add or reactivate another company first.";
    public const string HasCurrentEmployeesFormat = "{0} still has {1} current employee(s). Move them to another company or end their employment first.";
    public const string LogoSaved = "Logo saved.";
    public const string LogoRemoved = "Logo removed.";
    public const string LogoMissing = "Choose a PNG or JPEG file.";
    public const string LogoTooLarge = "The logo must be 1 MB or smaller.";
    public const string LogoUnsupported = "Use a PNG or JPEG of up to 2000 x 2000 pixels. Interlaced PNGs and CMYK JPEGs are not supported.";
    public const string NoLogo = "This company has no logo.";
    public const string SwitchAwayFirst = "You are working in this company. Switch to another company first.";
}
