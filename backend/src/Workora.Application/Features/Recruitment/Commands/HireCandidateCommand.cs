using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Creates the employee record of a candidate who accepted their offer (seat-checked).</summary>
public record HireCandidateCommand(
    Guid Id,
    Guid BranchId,
    Guid? ManagerId,
    EmploymentType? EmploymentType,
    string NationalId,
    DateOnly DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    string? Address) : IRequest<ApiResponse<CandidateDetailDto>>;
