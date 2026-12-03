using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to bulk upload employee records.
/// </summary>
public record BulkImportEmployeesCommand(List<BulkEmployeeItemDto> Employees) : IRequest<ApiResponse<int>>;
