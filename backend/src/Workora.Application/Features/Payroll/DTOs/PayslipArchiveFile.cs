using Workora.Application.Common.Models;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>A run's payslips as a ZIP.</summary>
public sealed record PayslipArchiveFile(Stream Content, string FileName, string ContentType) : IFileContent;
