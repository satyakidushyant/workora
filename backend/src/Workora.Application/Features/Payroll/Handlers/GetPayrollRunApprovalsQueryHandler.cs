using MediatR;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handler for <see cref="GetPayrollRunApprovalsQuery"/>.</summary>
public sealed class GetPayrollRunApprovalsQueryHandler : IRequestHandler<GetPayrollRunApprovalsQuery, ApiResponse<PayrollRunApprovalsDto>>
{
    private readonly IPayrollRepository _runs;
    private readonly IPayrollApprovalLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="GetPayrollRunApprovalsQueryHandler"/> class.</summary>
    public GetPayrollRunApprovalsQueryHandler(IPayrollRepository runs, IPayrollApprovalLoader loader)
    {
        _runs = runs;
        _loader = loader;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunApprovalsDto>> Handle(GetPayrollRunApprovalsQuery request, CancellationToken cancellationToken)
    {
        var run = await _runs.GetByIdAsync(request.Id, cancellationToken);
        if (run == null) return ApiResponse<PayrollRunApprovalsDto>.Fail(PayrollMessages.RunNotFound);
        return ApiResponse<PayrollRunApprovalsDto>.Success(await _loader.ViewAsync(run, cancellationToken));
    }
}
