using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>
/// Gets how the active company's month is covered by regular payroll runs (FR-28.1): not yet, by one company-wide run, or branch by
/// branch, with each active branch, its people and its run.
/// </summary>
/// <param name="Year">The year.</param>
/// <param name="Month">The month (1-12).</param>
public sealed record GetPayrollCoverageQuery(int Year, int Month) : IRequest<ApiResponse<PayrollCoverageDto>>;
