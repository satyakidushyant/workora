using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>What the employee record needs beyond the candidate and the accepted offer.</summary>
public record HireCandidateRequest(
    Guid BranchId,
    Guid? ManagerId,
    EmploymentType? EmploymentType,
    string NationalId,
    DateOnly DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    string? Address);
