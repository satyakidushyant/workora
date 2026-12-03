using FluentValidation;
using MediatR;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Model for a single employee record in a bulk import request.
/// </summary>
public record BulkEmployeeItemDto(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string NationalId,
    DateOnly DateOfBirth,
    DateOnly JoiningDate,
    Gender Gender,
    EmploymentType EmploymentType,
    int BranchId,
    int DepartmentId,
    int DesignationId,
    string? Phone = null);
