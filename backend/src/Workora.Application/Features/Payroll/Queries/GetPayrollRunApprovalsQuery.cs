using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>Gets where a run stands in its company's approval chain, what the caller may do, and its history.</summary>
/// <param name="Id">The run.</param>
public sealed record GetPayrollRunApprovalsQuery(Guid Id) : IRequest<ApiResponse<PayrollRunApprovalsDto>>;
