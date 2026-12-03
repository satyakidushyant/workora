using AutoMapper;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command for an authenticated employee to update their own profile contact details.
/// </summary>
public record UpdateMyEmployeeProfileCommand(
    string? Phone,
    string? Address) : IRequest<ApiResponse<EmployeeDetailDto>>;
