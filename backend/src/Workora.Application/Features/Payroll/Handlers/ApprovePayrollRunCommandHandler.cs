using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="ApprovePayrollRunCommand"/>.
/// </summary>
public class ApprovePayrollRunCommandHandler : IRequestHandler<ApprovePayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPayrollRunBuilder _builder;
    private readonly IPayrollApprovalRepository _approvals;
    private readonly INotifier _notifier;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApprovePayrollRunCommandHandler"/> class.
    /// </summary>
    public ApprovePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPayrollRunBuilder builder,
        IPayrollApprovalRepository approvals,
        INotifier notifier,
        IDateTimeProvider clock)
    {
        _approvals = approvals;
        _notifier = notifier;
        _clock = clock;
        _builder = builder;
        _payrollRepository = payrollRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(ApprovePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.Id, cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunNotFound);
        }

        if (run.Status != PayrollStatus.Calculated)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunMustBeCalculatedToApprove);
        }

        if (run.Payslips.Count == 0)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.ThisPayrollHasNoPayslipsAssign);
        }

        var approverUserId = 0;
        if (_currentUserService.UserId.HasValue)
        {
            var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
            if (user != null) approverUserId = user.Id;
        }

        // With an approval chain (FR-28.3) this signs the level waiting; only the last signature goes on to approve the run.
        var levels = await _approvals.LevelsAsync(run.CompanyId, cancellationToken);
        if (levels.Count > 0)
        {
            var signatures = PayrollApprovalChain.Signatures(levels, await _approvals.HistoryAsync(run.Id, cancellationToken), run.ApprovalRound);
            var turn = PayrollApprovalChain.TurnOf(levels, signatures, approverUserId, await _approvals.RoleIdsOfUserAsync(approverUserId, cancellationToken));
            if (turn.Level != null)
            {
                if (!turn.CanSign) return ApiResponse<PayrollRunDto>.Fail(turn.Reason!);
                await _approvals.AddAsync(PayrollRunApproval.Signed(run, turn.Level, approverUserId, _clock.UtcNow), cancellationToken);
                if (!turn.IsLast)
                {
                    var next = levels.Where(l => l.Level != turn.Level.Level && !signatures.ContainsKey(l.Level)).OrderBy(l => l.Level).First();
                    await _notifier.NotifyAsync(NotificationRecipients.RoleHolders(next.RoleId, PolicyNames.Payroll.Approve, run.CompanyId),
                        new NotificationContent(PayrollApprovalMessages.WaitingTitle,
                            string.Format(PayrollApprovalMessages.WaitingFormat, PayrollApprovalView.MonthName(run), next.Name),
                            NotificationType.Info, $"/app/payroll/runs/{run.Id}"), cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    return ApiResponse<PayrollRunDto>.Success(_mapper.Map<PayrollRunDto>(run),
                        string.Format(PayrollApprovalMessages.SignedFormat, turn.Level.Name, next.Name));
                }
            }
        }

        if (run.IsOffCycle)
        {
            // Off-cycle payslips are the adjustments entered; there is nothing to recalculate or settle.
            run.Approve(approverUserId);
            _payrollRepository.Update(run);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<PayrollRunDto>.Success(_mapper.Map<PayrollRunDto>(run), PayrollMessages.RunApproved);
        }

        // Settle the overtime, expense claims and loan instalments the payslips include. If any changed since the run
        // was calculated (approved, rejected, or settled by another run), the payslips are stale.
        var calculation = await _builder.CalculateAsync(run, cancellationToken);

        // A salary assigned or revised since the run was calculated changes the payslips too.
        var fresh = calculation.Payslips.ToDictionary(p => p.EmployeeId);
        if (fresh.Count != run.Payslips.Count
            || run.Payslips.Any(s => !fresh.TryGetValue(s.EmployeeId, out var f) || f.GrossSalary != s.GrossSalary || f.TotalDeductions != s.TotalDeductions))
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.OvertimeLoansOrExpenseClaimsChanged);
        }

        var settled = new List<PayrollAdjustments.Outcome>();
        foreach (var slip in run.Payslips)
        {
            calculation.Outcomes.TryGetValue(slip.EmployeeId, out var expected);
            if ((expected?.OvertimePay ?? 0m) != LineTotal(slip, PayrollAdjustments.OvertimeCode)
                || (expected?.Reimbursement ?? 0m) != LineTotal(slip, PayrollAdjustments.ReimbursementCode)
                || (expected?.LoanRecovery ?? 0m) != LineTotal(slip, PayrollAdjustments.LoanCode)
                || (expected?.EncashmentPay ?? 0m) != LineTotal(slip, PayrollAdjustments.EncashmentCode)
                || (expected?.ArrearsPay ?? 0m) != LineTotal(slip, PayrollAdjustments.ArrearsCode))
            {
                return ApiResponse<PayrollRunDto>.Fail(
                    PayrollMessages.OvertimeLoansOrExpenseClaimsChanged);
            }

            if (expected != null)
            {
                settled.Add(expected);
            }
        }

        var overtimeAmounts = settled.SelectMany(o => o.OvertimeAmounts).ToDictionary(p => p.Key, p => p.Value);
        var claimIds = settled.SelectMany(o => o.ClaimIds).ToHashSet();
        var instalmentIds = settled.SelectMany(o => o.InstalmentIds).ToHashSet();
        foreach (var overtime in calculation.Open.Overtime.Where(o => overtimeAmounts.ContainsKey(o.Id)))
        {
            overtime.MarkAsPaid(run.Id, overtimeAmounts[overtime.Id]);
        }

        var encashmentAmounts = settled.Where(o => o.EncashmentAmounts != null).SelectMany(o => o.EncashmentAmounts!).ToDictionary(p => p.Key, p => p.Value);
        foreach (var encashment in calculation.Open.Encashments.Where(e => encashmentAmounts.ContainsKey(e.Id)))
        {
            encashment.MarkAsPaid(run.Id, encashmentAmounts[encashment.Id]);
        }

        var arrearIds = settled.Where(o => o.ArrearIds != null).SelectMany(o => o.ArrearIds!).ToHashSet();
        foreach (var arrear in calculation.Open.Arrears.Where(a => arrearIds.Contains(a.Id)))
        {
            arrear.MarkAsPaid(run.Id);
        }

        foreach (var claim in calculation.Open.Claims.Where(c => claimIds.Contains(c.Id)))
        {
            claim.MarkAsReimbursed(run.Id);
        }

        foreach (var instalment in calculation.Open.Instalments.Where(i => instalmentIds.Contains(i.Id)))
        {
            instalment.MarkAsPaid(run.Id);
            instalment.LoanRecord.RecordRepayment(instalment.EmiAmount);
        }

        run.Approve(approverUserId);
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<PayrollRunDto>(run);
        return ApiResponse<PayrollRunDto>.Success(dto, PayrollMessages.RunApproved);
    }

    private static decimal LineTotal(Domain.Entities.Payslip slip, string code) =>
        slip.Items.Where(i => string.Equals(i.ComponentCode, code, StringComparison.OrdinalIgnoreCase)).Sum(i => i.Amount);
}
