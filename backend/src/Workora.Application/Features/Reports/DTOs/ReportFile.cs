using Workora.Application.Common.Models;

namespace Workora.Application.Features.Reports.DTOs;

/// <summary>A report as an Excel file.</summary>
public sealed record ReportFile(Stream Content, string FileName, string ContentType) : IFileContent;
