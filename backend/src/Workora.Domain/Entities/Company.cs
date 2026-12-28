using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a company (legal entity) owned by a tenant (organization).
/// </summary>
public class Company : TenantAuditableEntity
{
    /// <summary>
    /// The owning tenant (organization) navigation property.
    /// </summary>
    public Tenant Tenant { get; private set; } = null!;

    /// <summary>
    /// The official company name.
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>Row version (PostgreSQL <c>xmin</c>); a save against an older version is refused (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>
    /// The unique corporate code.
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// The legal registration number.
    /// </summary>
    public string? RegistrationNumber { get; private set; }

    /// <summary>
    /// The corporate tax identifier.
    /// </summary>
    public string? TaxId { get; private set; }

    /// <summary>
    /// The primary corporate email.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// The primary corporate phone number.
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// The official corporate website URL.
    /// </summary>
    public string? Website { get; private set; }

    /// <summary>
    /// The path or URL to the company logo image.
    /// </summary>
    public string? LogoUrl { get; private set; }

    /// <summary>
    /// The starting month of the fiscal year (1 to 12).
    /// </summary>
    public int FiscalYearStartMonth { get; private set; } = 1;

    /// <summary>
    /// The default base currency code (e.g. USD, EUR, INR).
    /// </summary>
    public string Currency { get; private set; } = "USD";

    /// <summary>
    /// The registered physical address of the company.
    /// </summary>
    public string? Address { get; private set; }

    /// <summary>Tax deduction account number (TAN).</summary>
    public string? Tan { get; private set; }

    /// <summary>GST identification number (GSTIN).</summary>
    public string? Gstin { get; private set; }

    /// <summary>EPFO establishment code.</summary>
    public string? PfEstablishmentCode { get; private set; }

    /// <summary>ESIC employer code.</summary>
    public string? EsicEmployerCode { get; private set; }

    /// <summary>Professional tax registration number.</summary>
    public string? PtRegistrationNumber { get; private set; }

    /// <summary>Who signs the tax certificates for the company, or null when not set (FR-29.6).</summary>
    public string? TaxSignatoryName { get; private set; }

    /// <summary>The designation of <see cref="TaxSignatoryName"/>.</summary>
    public string? TaxSignatoryDesignation { get; private set; }

    /// <summary>Two-letter Indian state code of the registered office.</summary>
    public string? StateCode { get; private set; }

    /// <summary>Storage key of the uploaded logo (PNG or JPEG), or null.</summary>
    public string? LogoFileKey { get; private set; }

    private readonly List<Branch> _branches = new();
    /// <summary>
    /// Gets the collection of branches under this company.
    /// </summary>
    public IReadOnlyCollection<Branch> Branches => _branches.AsReadOnly();

    private readonly List<Department> _departments = new();
    /// <summary>
    /// Gets the collection of departments under this company.
    /// </summary>
    public IReadOnlyCollection<Department> Departments => _departments.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Company() { }

    /// <summary>
    /// Creates a new Company instance.
    /// </summary>
    public static Company Create(
        string name,
        string code,
        string? registrationNumber = null,
        string? taxId = null,
        string? email = null,
        string? phone = null,
        string? website = null,
        int fiscalYearStartMonth = 1,
        string currency = "USD",
        string? address = null)
    {
        return new Company
        {
            Name = name,
            Code = code.ToUpperInvariant(),
            RegistrationNumber = registrationNumber,
            TaxId = taxId,
            Email = email,
            Phone = phone,
            Website = website,
            FiscalYearStartMonth = fiscalYearStartMonth,
            Currency = currency.ToUpperInvariant(),
            Address = address,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates the company's profile information.
    /// </summary>
    public void UpdateProfile(
        string name,
        string? registrationNumber,
        string? taxId,
        string? email,
        string? phone,
        string? website,
        int fiscalYearStartMonth,
        string currency,
        string? address)
    {
        Name = name;
        RegistrationNumber = registrationNumber;
        TaxId = taxId;
        Email = email;
        Phone = phone;
        Website = website;
        FiscalYearStartMonth = fiscalYearStartMonth;
        Currency = currency.ToUpperInvariant();
        Address = address;
    }

    /// <summary>
    /// Updates the company logo URL.
    /// </summary>
    public void SetLogoFile(string? fileKey)
    {
        LogoFileKey = fileKey;
    }

    /// <summary>
    /// Sets the Indian statutory registrations used on payslips, returns and letters.
    /// </summary>
    public void SetStatutoryIds(string? tan, string? gstin, string? pfEstablishmentCode, string? esicEmployerCode, string? ptRegistrationNumber, string? stateCode)
    {
        Tan = tan;
        Gstin = gstin;
        PfEstablishmentCode = pfEstablishmentCode;
        EsicEmployerCode = esicEmployerCode;
        PtRegistrationNumber = ptRegistrationNumber;
        StateCode = stateCode;
    }

    /// <summary>Sets who signs the tax certificates; blank values are stored as null.</summary>
    public void SetTaxSignatory(string? name, string? designation)
    {
        TaxSignatoryName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        TaxSignatoryDesignation = string.IsNullOrWhiteSpace(designation) ? null : designation.Trim();
    }

    /// <summary>Stops the company being used; its data stays.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Makes a deactivated company usable again.</summary>
    public void Activate() => IsActive = true;
}
