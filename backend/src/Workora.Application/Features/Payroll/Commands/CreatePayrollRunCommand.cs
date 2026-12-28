using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to initiate and calculate monthly payroll for all eligible employees in a company, or in one of its branches when
/// <paramref name="BranchId"/> is given (FR-28.1). A month is run for the whole company or branch by branch, never both.
/// </summary>
/// <param name="CompanyId">The company.</param>
/// <param name="PeriodMonth">The month (1-12).</param>
/// <param name="PeriodYear">The year.</param>
/// <param name="BranchId">The branch to run, or null for the whole company.</param>
public record CreatePayrollRunCommand(
    Guid CompanyId,
    int PeriodMonth,
    int PeriodYear,
    Guid? BranchId = null) : IRequest<ApiResponse<PayrollRunDetailDto>>, IPayrollCompanyCommand
{
    /// <inheritdoc />
    Guid? IPayrollCompanyCommand.LockedCompanyId => CompanyId;
}
