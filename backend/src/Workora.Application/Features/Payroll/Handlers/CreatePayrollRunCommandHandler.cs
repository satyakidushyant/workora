using AutoMapper;
using MediatR;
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
/// Handler for <see cref="CreatePayrollRunCommand"/>: creates the month's run for a company and works out every
/// payslip. A month that already has a calculated or cancelled run is recalculated; an approved or paid month is refused.
/// </summary>
public class CreatePayrollRunCommandHandler : IRequestHandler<CreatePayrollRunCommand, ApiResponse<PayrollRunDetailDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IPayrollRunBuilder _builder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPayrollApprovalNotices _notices;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreatePayrollRunCommandHandler"/> class.
    /// </summary>
    public CreatePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        ICompanyRepository companyRepository,
        IPayrollRunBuilder builder,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPayrollApprovalNotices notices)
    {
        _notices = notices;
        _payrollRepository = payrollRepository;
        _companyRepository = companyRepository;
        _builder = builder;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDetailDto>> Handle(CreatePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(CompanyMessages.NotFound);
        }

        var closed = await _payrollRepository.GetClosedFinancialYearNameAsync(request.CompanyId, request.PeriodYear, request.PeriodMonth, cancellationToken);
        if (closed != null)
        {
            var message = string.Format(PayrollMessages.FinancialYearClosedFormat, closed);
            return ApiResponse<PayrollRunDetailDto>.Fail(message, [new FieldError("PeriodMonth", message)]);
        }

        var existing = await _payrollRepository.GetByPeriodAsync(request.CompanyId, request.PeriodMonth, request.PeriodYear, cancellationToken);
        if (existing != null && !existing.CanRecalculate)
        {
            var message = existing.Status == PayrollStatus.Disbursed
                ? PayrollMessages.PayrollForThisMonthHasAlready
                : PayrollMessages.PayrollForThisMonthIsAlready;
            return ApiResponse<PayrollRunDetailDto>.Fail(message, [new FieldError("PeriodMonth", message)]);
        }

        var run = existing ?? PayrollRun.Create(request.CompanyId, request.PeriodMonth, request.PeriodYear);
        var withoutSalary = await _builder.BuildAsync(run, cancellationToken);

        if (existing == null)
        {
            await _payrollRepository.AddAsync(run, cancellationToken);
        }
        else
        {
            _payrollRepository.Update(run);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Saved first so the notice links to the run's id.
        await _notices.RunCalculatedAsync(run, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var loaded = await _payrollRepository.GetWithPayslipsAsync(run.Id, cancellationToken);
        var dto = _mapper.Map<PayrollRunDetailDto>(loaded ?? run) with { EmployeesWithoutSalary = withoutSalary };
        return ApiResponse<PayrollRunDetailDto>.Success(dto, PayrollMessages.RunCreated);
    }
}
