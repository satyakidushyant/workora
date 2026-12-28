using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>
/// Query to download employee payslip for a specific payroll run.
/// </summary>
public record GetEmployeePayslipQuery(Guid PayrollRunId, Guid EmployeeId) : IRequest<ApiResponse<PayslipDto>>;
