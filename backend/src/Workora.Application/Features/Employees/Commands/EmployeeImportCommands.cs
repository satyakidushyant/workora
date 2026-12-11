using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>Checks an uploaded .xlsx or .csv file of new employees for the active company without saving anything (FR-13.5).</summary>
public sealed record PreviewEmployeeImportCommand(UploadedFile? File) : IRequest<ApiResponse<EmployeeImportPreviewDto>>;

/// <summary>Adds every employee in the file to the active company, or none if any row has a problem (FR-13.5, FR-02.6).</summary>
public sealed record ImportEmployeesCommand(UploadedFile? File) : IRequest<ApiResponse<EmployeeImportResultDto>>;
