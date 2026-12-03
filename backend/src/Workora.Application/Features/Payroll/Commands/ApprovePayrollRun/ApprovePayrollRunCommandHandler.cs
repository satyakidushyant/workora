using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands.ApprovePayrollRun;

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
    private readonly PayrollRunBuilder _builder;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApprovePayrollRunCommandHandler"/> class.
    /// </summary>
    public ApprovePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        PayrollRunBuilder builder)
    {
        _builder = builder;
        _payrollRepository = payrollRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(ApprovePayrollRunCommand request, CancellationToken ct)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.Id, ct);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(ResponseMessage.PayrollRunNotFound.GetDescription());
        }

        if (run.Status != PayrollStatus.Calculated)
        {
            return ApiResponse<PayrollRunDto>.Fail(ResponseMessage.PayrollRunMustBeCalculatedToApprove.GetDescription());
        }

        if (run.Payslips.Count == 0)
        {
            return ApiResponse<PayrollRunDto>.Fail("This payroll has no payslips. Assign salaries and calculate it again.");
        }

        var approverUserId = 0;
        if (_currentUserService.UserId.HasValue)
        {
            var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, ct);
            if (user != null) approverUserId = user.Id;
        }

        // Settle the expense claims and loan instalments the payslips include. If they changed since the run was
        // calculated (a claim approved or rejected, an instalment recovered elsewhere), the payslips are stale.
        var adjustments = await _builder.LoadAdjustmentsAsync(run, ct);
        var claimIds = new HashSet<int>();
        var instalmentIds = new HashSet<int>();
        foreach (var slip in run.Payslips)
        {
            var reimbursement = LineTotal(slip, PayrollAdjustments.ReimbursementCode);
            var recovery = LineTotal(slip, PayrollAdjustments.LoanCode);
            var (gross, deductions, net) = PayrollAdjustments.Unadjusted(
                slip.GrossSalary, slip.TotalDeductions, slip.NetSalary, reimbursement, recovery);
            var expected = PayrollAdjustments.Apply(
                gross, deductions, net, adjustments.ClaimsFor(slip.EmployeeId), adjustments.InstalmentsFor(slip.EmployeeId));
            if (expected.Reimbursement != reimbursement || expected.LoanRecovery != recovery)
            {
                return ApiResponse<PayrollRunDto>.Fail(
                    "Loans or expense claims changed since this payroll was calculated. Calculate it again.");
            }

            claimIds.UnionWith(expected.ClaimIds);
            instalmentIds.UnionWith(expected.InstalmentIds);
        }

        foreach (var claim in adjustments.Claims.Where(c => claimIds.Contains(c.Id)))
        {
            claim.MarkAsReimbursed(run.Id);
        }

        foreach (var instalment in adjustments.Instalments.Where(i => instalmentIds.Contains(i.Id)))
        {
            instalment.MarkAsPaid(run.Id);
            instalment.LoanRecord.RecordRepayment(instalment.EmiAmount);
        }

        run.Approve(approverUserId);
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(ct);

        var dto = _mapper.Map<PayrollRunDto>(run);
        return ApiResponse<PayrollRunDto>.Success(dto, ResponseMessage.PayrollRunApproved.GetDescription());
    }

    private static decimal LineTotal(Domain.Entities.Payslip slip, string code) =>
        slip.Items.Where(i => string.Equals(i.ComponentCode, code, StringComparison.OrdinalIgnoreCase)).Sum(i => i.Amount);
}
