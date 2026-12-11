using System.Globalization;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Employees.Import;

/// <summary>A column of the employee import file.</summary>
public sealed record EmployeeImportColumn(string Header, bool Required, string Help, string Example, params string[] Aliases);

/// <summary>The columns of the employee import file, the values it accepts, and how cells are read (FR-13.5).</summary>
public static class EmployeeImportColumns
{
    public static readonly EmployeeImportColumn FirstName = new("First name", true, "Up to 100 characters.", "Asha", "firstname", "givenname");
    public static readonly EmployeeImportColumn LastName = new("Last name", true, "Up to 100 characters.", "Rao", "lastname", "surname", "familyname");
    public static readonly EmployeeImportColumn Email = new("Email", true, "Work email; must not belong to another employee.", "asha.rao@yourcompany.com", "email", "emailaddress", "workemail");
    public static readonly EmployeeImportColumn Phone = new("Phone", false, "Up to 20 characters.", "9820012345", "phone", "mobile", "phonenumber", "mobilenumber");
    public static readonly EmployeeImportColumn NationalId = new("National ID (PAN)", true, "PAN or other national ID; must not belong to another employee.", "ABCDE1234F", "nationalidpan", "nationalid", "pan", "pannumber");
    public static readonly EmployeeImportColumn DateOfBirth = new("Date of birth", true, "A date: 1995-04-01 or 01/04/1995 (day first).", "1995-04-01", "dateofbirth", "dob", "birthdate");
    public static readonly EmployeeImportColumn Gender = new("Gender", true, "Male, Female, Other or Prefer not to say.", "Female", "gender", "sex");
    public static readonly EmployeeImportColumn MaritalStatus = new("Marital status", false, "Single, Married, Divorced or Widowed. Blank means Single.", "Single", "maritalstatus");
    public static readonly EmployeeImportColumn JoiningDate = new("Joining date", true, "A date; the employee must be at least 18 on it.", "2026-04-01", "joiningdate", "dateofjoining", "hiredate", "doj");
    public static readonly EmployeeImportColumn EmploymentType = new("Employment type", true, "Full-time, Part-time, Contract or Intern.", "Full-time", "employmenttype", "type");
    public static readonly EmployeeImportColumn Branch = new("Branch", true, "A branch name or code from the Branches sheet.", "HQ", "branch", "location", "office");
    public static readonly EmployeeImportColumn Department = new("Department", true, "A department name or code from the Departments sheet.", "Engineering", "department", "dept");
    public static readonly EmployeeImportColumn Designation = new("Designation", true, "A designation of that department, from the Departments sheet.", "Engineer", "designation", "title", "jobtitle", "role");
    public static readonly EmployeeImportColumn ManagerEmail = new("Manager email", false, "Email of an existing employee of this company. Optional.", "", "manageremail", "manager", "reportsto");
    public static readonly EmployeeImportColumn Address = new("Address", false, "Up to 500 characters. Optional.", "", "address");

    /// <summary>All columns, in template order.</summary>
    public static readonly IReadOnlyList<EmployeeImportColumn> All =
    [
        FirstName, LastName, Email, Phone, NationalId, DateOfBirth, Gender, MaritalStatus, JoiningDate, EmploymentType,
        Branch, Department, Designation, ManagerEmail, Address,
    ];

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd", "yyyy-M-d", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "d.M.yyyy",
        "d MMM yyyy", "dd MMM yyyy", "d-MMM-yyyy", "dd-MMM-yyyy", "d MMMM yyyy", "yyyy-MM-ddTHH:mm:ss",
    ];

    /// <summary>Lower-case letters and digits only, for matching headers and choices.</summary>
    public static string Key(string? value) => new((value ?? string.Empty).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>The position of each known column in <paramref name="headers"/>; unknown headers are ignored.</summary>
    public static Dictionary<EmployeeImportColumn, int> Locate(IReadOnlyList<string> headers)
    {
        var found = new Dictionary<EmployeeImportColumn, int>();
        for (var i = 0; i < headers.Count; i++)
        {
            var key = Key(headers[i]);
            var column = All.FirstOrDefault(c => c.Aliases.Contains(key) || Key(c.Header) == key);
            if (column != null && !found.ContainsKey(column))
            {
                found[column] = i;
            }
        }

        return found;
    }

    /// <summary>Reads a date written as text or, from .xlsx files, as an Excel serial number.</summary>
    public static DateOnly? ParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(value.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return DateOnly.FromDateTime(date);
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial) && serial is >= 1 and < 2958466)
        {
            return DateOnly.FromDateTime(DateTime.FromOADate(Math.Floor(serial)));
        }

        return null;
    }

    public static Gender? ParseGender(string value) => Key(value) switch
    {
        "male" or "m" => Domain.Enums.Gender.Male,
        "female" or "f" => Domain.Enums.Gender.Female,
        "other" or "o" => Domain.Enums.Gender.Other,
        "prefernottosay" => Domain.Enums.Gender.PreferNotToSay,
        _ => null,
    };

    public static MaritalStatus? ParseMaritalStatus(string value) => Key(value) switch
    {
        "" or "single" or "unmarried" => Domain.Enums.MaritalStatus.Single,
        "married" => Domain.Enums.MaritalStatus.Married,
        "divorced" => Domain.Enums.MaritalStatus.Divorced,
        "widowed" => Domain.Enums.MaritalStatus.Widowed,
        _ => null,
    };

    public static EmploymentType? ParseEmploymentType(string value) => Key(value) switch
    {
        "fulltime" or "permanent" => Domain.Enums.EmploymentType.FullTime,
        "parttime" => Domain.Enums.EmploymentType.PartTime,
        "contract" or "contractor" => Domain.Enums.EmploymentType.Contract,
        "intern" or "internship" or "trainee" => Domain.Enums.EmploymentType.Intern,
        _ => null,
    };
}
