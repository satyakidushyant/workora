using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to promote an employee to a new designation.
/// </summary>
public record PromoteEmployeeCommand(
    int Id,
    int NewDesignationId,
    decimal? NewBasicSalary = null,
    string? Remarks = null) : IRequest<ApiResponse<EmployeeDto>>;
