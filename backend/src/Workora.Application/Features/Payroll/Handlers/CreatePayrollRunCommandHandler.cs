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
/// Handler for <see cref="CreatePayrollRunCommand"/>: creates the month's run for a company, or for one of its branches, and works out
/// every payslip (FR-28.1). A month is run for the whole company or branch by branch, never both, and a branch once; cancelled runs
/// do not count, and a cancelled run of the same company or branch is calculated again instead of adding another. The payroll month
/// lock (<see cref="Workora.Application.Common.Interfaces.IPayrollCompanyCommand"/>) is held, so two runs of one month cannot be made at once.
/// </summary>
public class CreatePayrollRunCommandHandler : IRequestHandler<CreatePayrollRunCommand, ApiResponse<PayrollRunDetailDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IPayrollRunBuilder _builder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPayrollApprovalNotices _notices;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreatePayrollRunCommandHandler"/> class.
    /// </summary>
    /// <param name="payrollRepository">Payroll runs.</param>
    /// <param name="companyRepository">Companies.</param>
    /// <param name="branchRepository">Branches.</param>
    /// <param name="builder">Works out the payslips.</param>
    /// <param name="unitOfWork">Saves the changes.</param>
    /// <param name="mapper">Maps the run.</param>
    /// <param name="notices">Tells approvers a run is ready.</param>
    public CreatePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        ICompanyRepository companyRepository,
        IBranchRepository branchRepository,
        IPayrollRunBuilder builder,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPayrollApprovalNotices notices,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _branchRepository = branchRepository;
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
        var company = await _companyRepository.GetByUuidAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(CompanyMessages.NotFound);
        }

        var closed = await _payrollRepository.GetClosedFinancialYearNameAsync(company.Id, request.PeriodYear, request.PeriodMonth, cancellationToken);
        if (closed != null)
        {
            var message = string.Format(PayrollMessages.FinancialYearClosedFormat, closed);
            return ApiResponse<PayrollRunDetailDto>.Fail(message, [new FieldError("PeriodMonth", message)]);
        }

        string? branchName = null;
        int? branchId = null;
        if (request.BranchId is Guid branchUuid)
        {
            var branch = await _branchRepository.GetByUuidAsync(branchUuid, cancellationToken);
            if (branch == null || branch.CompanyId != company.Id || !branch.IsActive)
            {
                return ApiResponse<PayrollRunDetailDto>.Fail(PayrollMessages.ChooseActiveBranch,
                    [new FieldError(nameof(CreatePayrollRunCommand.BranchId), PayrollMessages.ChooseActiveBranch)]);
            }

            branchName = branch.Name;
            branchId = branch.Id;
        }

        var runs = await _payrollRepository.GetRegularRunsForPeriodAsync(company.Id, request.PeriodMonth, request.PeriodYear, cancellationToken);
        var conflict = PayrollRunScope.Conflict(runs, branchId, branchName, request.PeriodYear, request.PeriodMonth);
        if (conflict != null)
        {
            var field = request.BranchId.HasValue ? nameof(CreatePayrollRunCommand.BranchId) : nameof(CreatePayrollRunCommand.PeriodMonth);
            return ApiResponse<PayrollRunDetailDto>.Fail(conflict, [new FieldError(field, conflict)]);
        }

        // A cancelled run of the same company or branch is calculated again rather than another added beside it.
        var cancelled = runs.Where(r => r.Status == PayrollStatus.Cancelled && r.BranchId == branchId).MaxBy(r => r.Id);
        var existing = cancelled == null ? null : await _payrollRepository.GetWithPayslipsAsync(cancelled.Id, cancellationToken);
        var run = existing ?? PayrollRun.Create(company.Id, request.PeriodMonth, request.PeriodYear, branchId);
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
        var dto = (await _mapper.Map<PayrollRunDetailDto>(loaded ?? run).WithUuidsAsync(loaded ?? run, _ids, cancellationToken)) with { EmployeesWithoutSalary = withoutSalary };
        return ApiResponse<PayrollRunDetailDto>.Success(dto, PayrollMessages.RunCreated);
    }
}
