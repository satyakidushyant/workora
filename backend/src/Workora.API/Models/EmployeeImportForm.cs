namespace Workora.API.Models;

/// <summary>An employee import upload.</summary>
public class EmployeeImportForm
{
    /// <summary>The .xlsx or .csv file, up to 2 MB and 1000 employees.</summary>
    public IFormFile? File { get; set; }
}
