using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.Tenancy.Common;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions;

/// <summary>
/// Streams a tenant export and deletes the temporary file when the response is done.
/// </summary>
public static class TenantExportResult
{
    /// <summary>Returns a file result for <paramref name="export"/>.</summary>
    public static IActionResult From(TenantExportFile export)
    {
        var stream = new FileStream(export.FilePath, FileMode.Open, FileAccess.Read, FileShare.None, 81920,
            FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        return new FileStreamResult(stream, ContentTypes.Zip) { FileDownloadName = export.FileName };
    }
}
