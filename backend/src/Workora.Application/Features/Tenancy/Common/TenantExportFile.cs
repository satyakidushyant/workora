using Microsoft.Extensions.Logging;
using MediatR;

namespace Workora.Application.Features.Tenancy.Common;

/// <summary>
/// A tenant export written to a temporary file. The caller streams it and the file is deleted when closed.
/// </summary>
/// <param name="FilePath">The temporary ZIP file.</param>
/// <param name="FileName">The download file name.</param>
public sealed record TenantExportFile(string FilePath, string FileName);
