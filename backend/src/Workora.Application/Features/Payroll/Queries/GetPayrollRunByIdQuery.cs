using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>
/// Query to retrieve a payroll run with all payslips and itemized breakdown.
/// </summary>
public record GetPayrollRunByIdQuery(Guid Id) : IRequest<ApiResponse<PayrollRunDetailDto>>;
