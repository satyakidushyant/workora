using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetPayrollDisbursementFileQuery"/>: lists the bank transfers of an approved or paid run.
/// </summary>
public class GetPayrollDisbursementFileQueryHandler : IRequestHandler<GetPayrollDisbursementFileQuery, ApiResponse<PayrollDisbursementFileDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IGenericRepository<EmployeeBankDetail> _bankDetails;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayrollDisbursementFileQueryHandler"/> class.
    /// </summary>
    public GetPayrollDisbursementFileQueryHandler(IPayrollRepository payrollRepository, IGenericRepository<EmployeeBankDetail> bankDetails, IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _bankDetails = bankDetails;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollDisbursementFileDto>> Handle(GetPayrollDisbursementFileQuery request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.PayrollRunId, cancellationToken), cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollDisbursementFileDto>.Fail(PayrollMessages.RunNotFound);
        }

        if (run.Status is not (PayrollStatus.Approved or PayrollStatus.Disbursed))
        {
            return ApiResponse<PayrollDisbursementFileDto>.Fail(PayrollMessages.ApprovePayrollBeforeDownloadingBankFile);
        }

        var employeeIds = run.Payslips.Select(p => p.EmployeeId).Distinct().ToList();
        var accounts = _bankDetails.GetQueryable()
            .Where(b => employeeIds.Contains(b.EmployeeId))
            .ToList()
            .GroupBy(b => b.EmployeeId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Id).First());

        var rows = run.Payslips
            .OrderBy(p => p.EmployeeCode)
            .Select(p =>
            {
                accounts.TryGetValue(p.EmployeeId, out var bank);
                return new PayrollDisbursementRowDto(
                    p.EmployeeCode, p.EmployeeName, p.NetSalary,
                    bank?.AccountHolderName, bank?.BankName, bank?.AccountNumber, bank?.BranchCode);
            })
            .ToList();

        var dto = new PayrollDisbursementFileDto
        {
            PayrollRunId = run.Uuid,
            PeriodMonth = run.PeriodMonth,
            PeriodYear = run.PeriodYear,
            TotalAmount = run.TotalNetPay,
            MissingBankDetails = rows.Count(r => r.AccountNumber == null),
            Rows = rows
        };
        return ApiResponse<PayrollDisbursementFileDto>.Success(dto, PayrollMessages.DisbursementFileGenerated);
    }
}
