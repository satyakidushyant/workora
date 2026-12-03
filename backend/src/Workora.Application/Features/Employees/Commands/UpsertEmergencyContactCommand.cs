using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to add or update an emergency contact for an employee.
/// </summary>
public record UpsertEmergencyContactCommand(
    int EmployeeId,
    int? Id,
    string Name,
    string Relationship,
    string PhoneNumber,
    string? AlternativePhoneNumber,
    bool IsPrimary) : IRequest<ApiResponse<bool>>;
