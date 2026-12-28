using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to update an existing salary structure.
/// </summary>
public record UpdateSalaryStructureCommand(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<CreateSalaryComponentDto> Components,
    uint? Version = null) : IRequest<ApiResponse<SalaryStructureDto>>;
