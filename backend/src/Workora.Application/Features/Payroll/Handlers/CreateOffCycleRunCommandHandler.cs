using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handles <see cref="CreateOffCycleRunCommand"/>: one payslip per employee from the adjustments entered. The run is
/// then approved and paid like any other, and is never recalculated.
/// </summary>
public sealed class CreateOffCycleRunCommandHandler : IRequestHandler<CreateOffCycleRunCommand, ApiResponse<PayrollRunDetailDto>>
{
    /// <summary>Code of an amount paid on an off-cycle payslip.</summary>
    public const string EarningCode = "ADJUSTMENT";

    /// <summary>Code of an amount recovered on an off-cycle payslip.</summary>
    public const string DeductionCode = "RECOVERY";

    private readonly IPayrollRepository _payroll;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPayrollApprovalNotices _notices;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateOffCycleRunCommandHandler"/> class.
    /// </summary>
    public CreateOffCycleRunCommandHandler(IPayrollRepository payroll, ITenantContext tenant, IUnitOfWork unitOfWork, IMapper mapper,
        IPayrollApprovalNotices notices,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _notices = notices;
        _payroll = payroll;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDetailDto>> Handle(CreateOffCycleRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId is null)
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(PayrollMessages.ValidCompanyIDIsRequired);
        }

        var closed = await _payroll.GetClosedFinancialYearNameAsync(companyId.Value, request.PeriodYear, request.PeriodMonth, cancellationToken);
        if (closed != null)
        {
            var message = string.Format(PayrollMessages.FinancialYearClosedFormat, closed);
            return ApiResponse<PayrollRunDetailDto>.Fail(message, [new FieldError("PeriodMonth", message)]);
        }

        // The month is locked once its company-wide run, or one of its branch runs (FR-28.1), is approved or paid.
        var regular = await _payroll.GetRegularRunsForPeriodAsync(companyId.Value, request.PeriodMonth, request.PeriodYear, cancellationToken);
        if (!regular.Any(r => r.Status is PayrollStatus.Approved or PayrollStatus.Disbursed))
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(PayrollMessages.OffCycleNeedsLockedRun,
                [new FieldError("PeriodMonth", PayrollMessages.OffCycleNeedsLockedRun)]);
        }

        var ids = await _ids.IdsOrNoMatchAsync<Employee>(request.Lines.Select(l => l.EmployeeId), cancellationToken);
        var employees = (await _payroll.GetCompanyEmployeesAsync(companyId.Value, ids, cancellationToken)).ToDictionary(e => e.Uuid);
        if (employees.Count != ids.Count)
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(PayrollMessages.EmployeeNotInCompany,
                [new FieldError("Lines", PayrollMessages.EmployeeNotInCompany)]);
        }

        var payslips = new List<Payslip>();
        foreach (var group in request.Lines.GroupBy(l => l.EmployeeId))
        {
            var employee = employees[group.Key];
            var name = $"{employee.FirstName} {employee.LastName}".Trim();
            var items = group
                .Select(l => PayslipItem.Create(0, l.Name.Trim(), l.Type == ComponentType.Earning ? EarningCode : DeductionCode, l.Type, Math.Round(l.Amount, 2)))
                .ToList();
            var gross = items.Where(i => i.Type == ComponentType.Earning).Sum(i => i.Amount);
            var deductions = items.Where(i => i.Type == ComponentType.Deduction).Sum(i => i.Amount);
            if (gross < deductions)
            {
                var message = string.Format(System.Globalization.CultureInfo.InvariantCulture, PayrollMessages.NetPayBelowZeroFormat, name);
                return ApiResponse<PayrollRunDetailDto>.Fail(message, [new FieldError("Lines", message)]);
            }

            payslips.Add(Payslip.Create(0, employee.Id, employee.EmployeeCode, name, gross, deductions, gross - deductions, items));
        }

        var run = PayrollRun.CreateOffCycle(companyId.Value, request.PeriodMonth, request.PeriodYear, request.Reason.Trim());
        run.SetPayslips(payslips.OrderBy(p => p.EmployeeCode));
        await _payroll.AddAsync(run, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Saved first so the notice links to the run's id.
        await _notices.RunCalculatedAsync(run, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var loaded = await _payroll.GetWithPayslipsAsync(run.Id, cancellationToken);
        return ApiResponse<PayrollRunDetailDto>.Success(await _mapper.Map<PayrollRunDetailDto>(loaded ?? run).WithUuidsAsync(loaded ?? run, _ids, cancellationToken), PayrollMessages.OffCycleRunCreated);
    }
}
