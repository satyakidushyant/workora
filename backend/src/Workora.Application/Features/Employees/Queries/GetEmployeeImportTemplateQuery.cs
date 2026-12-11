using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Queries;

/// <summary>The employee import template for the active company, with its branches, departments and designations.</summary>
public sealed record GetEmployeeImportTemplateQuery : IRequest<ApiResponse<EmployeeImportTemplateFile>>;
