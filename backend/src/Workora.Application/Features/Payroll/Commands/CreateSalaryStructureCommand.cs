using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to create a salary structure with itemized components.
/// </summary>
public record CreateSalaryStructureCommand(
    Guid CompanyId,
    string Name,
    string? Description,
    IReadOnlyList<CreateSalaryComponentDto> Components) : IRequest<ApiResponse<SalaryStructureDto>>;
