using Workora.Application.Common.Models;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.DTOs;

/// <summary>One row of an employee import as checked; <see cref="Problems"/> are keyed by column header.</summary>
public sealed record EmployeeImportRowDto(
    int Row,
    string Name,
    string Email,
    string? Branch,
    string? Department,
    string? Designation,
    DateOnly? JoiningDate,
    IReadOnlyList<FieldError> Problems);

/// <summary>What importing a file would do. <see cref="Problem"/> is a problem with the whole file or the plan's seats.</summary>
public sealed record EmployeeImportPreviewDto(
    int Total,
    int Ready,
    int WithProblems,
    bool CanImport,
    string? Problem,
    IReadOnlyList<EmployeeImportRowDto> Rows);

/// <summary>The outcome of an import.</summary>
public sealed record EmployeeImportResultDto(int Imported);

/// <summary>The import template workbook.</summary>
public sealed record EmployeeImportTemplateFile(Stream Content, string FileName, string ContentType) : IFileContent;
