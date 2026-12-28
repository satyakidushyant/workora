using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to terminate an employee's employment.
/// </summary>
public record TerminateEmployeeCommand(
    Guid Id,
    DateOnly TerminationDate,
    string? Reason) : IRequest<ApiResponse<bool>>;
