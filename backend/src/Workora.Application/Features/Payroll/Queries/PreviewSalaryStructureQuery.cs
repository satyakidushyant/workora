using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>A full month's pay for a monthly basic under structure lines not yet saved.</summary>
public sealed record PreviewSalaryStructureQuery(decimal MonthlyBasic, IReadOnlyList<CreateSalaryComponentDto>? Components)
    : IRequest<ApiResponse<SalaryPreviewDto>>;
