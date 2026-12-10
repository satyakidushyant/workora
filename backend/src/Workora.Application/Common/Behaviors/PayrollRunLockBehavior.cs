using MediatR;
using Workora.Application.Common.Interfaces;

namespace Workora.Application.Common.Behaviors;

/// <summary>
/// Takes the payroll month lock before any command that creates or changes a payroll run (NFR-SEC.6, NFR-PERF.1), so two
/// people cannot calculate, approve, cancel or pay the same month at the same time.
/// </summary>
public class PayrollRunLockBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly IPayrollRunLock _lock;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the behavior.</summary>
    public PayrollRunLockBehavior(IPayrollRunLock payrollLock, ITenantContext tenant)
    {
        _lock = payrollLock;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        switch (request)
        {
            case IPayrollRunCommand run:
                await _lock.AcquireForRunAsync(run.LockedRunId, cancellationToken);
                break;
            case IPayrollPeriodCommand period when (period.LockedCompanyId ?? _tenant.ResolveCompanyId()) is { } companyId:
                await _lock.AcquireAsync(companyId, period.PeriodYear, period.PeriodMonth, cancellationToken);
                break;
        }

        return await next();
    }
}
