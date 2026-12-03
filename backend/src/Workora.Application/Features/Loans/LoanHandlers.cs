using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans;

/// <summary>Handler for <see cref="GetLoansListQuery"/>.</summary>
public class GetLoansListQueryHandler : IRequestHandler<GetLoansListQuery, ApiResponse<PagedResponse<LoanDto>>>
{
    private readonly ILoanRepository _loans;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetLoansListQueryHandler(ILoanRepository loans, ITenantContext tenant)
    {
        _loans = loans;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<LoanDto>>> Handle(GetLoansListQuery request, CancellationToken ct)
    {
        var companyId = _tenant.ResolveCompanyId(request.CompanyId) ?? -1;
        var (items, total) = await _loans.GetPagedAsync(companyId, request.Status, request.SearchTerm, request.PageNumber, request.PageSize, ct);
        return ApiResponse<PagedResponse<LoanDto>>.Success(new PagedResponse<LoanDto>(
            items.Select(l => LoanDto.From(l, false)).ToList(), total, request.PageNumber, request.PageSize));
    }
}

/// <summary>Handler for <see cref="GetLoanByIdQuery"/>.</summary>
public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetLoanByIdQueryHandler(ILoanRepository loans) => _loans = loans;

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(GetLoanByIdQuery request, CancellationToken ct)
    {
        var loan = await _loans.GetWithSchedulesAsync(request.Id, ct);
        return loan == null
            ? ApiResponse<LoanDto>.Fail(ResponseMessage.LoanNotFound.GetDescription())
            : ApiResponse<LoanDto>.Success(LoanDto.From(loan, true));
    }
}

/// <summary>Handler for <see cref="GetMyLoansQuery"/>.</summary>
public class GetMyLoansQueryHandler : IRequestHandler<GetMyLoansQuery, ApiResponse<IReadOnlyList<LoanDto>>>
{
    private readonly ILoanRepository _loans;
    private readonly SelfServiceEmployeeResolver _self;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetMyLoansQueryHandler(ILoanRepository loans, SelfServiceEmployeeResolver self)
    {
        _loans = loans;
        _self = self;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LoanDto>>> Handle(GetMyLoansQuery request, CancellationToken ct)
    {
        var (employee, error) = await _self.ResolveAsync(ct);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LoanDto>>.Fail(error!.Value.GetDescription());
        }

        var loans = await _loans.GetByEmployeeIdAsync(employee.Id, ct);
        return ApiResponse<IReadOnlyList<LoanDto>>.Success(loans.Select(l => LoanDto.From(l, true)).ToList());
    }
}

/// <summary>Handler for <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandHandler : IRequestHandler<ApplyForLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly SelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ApplyForLoanCommandHandler(ILoanRepository loans, SelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _loans = loans;
        _self = self;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ApplyForLoanCommand request, CancellationToken ct)
    {
        var (employee, error) = await _self.ResolveAsync(ct);
        if (employee == null)
        {
            return ApiResponse<LoanDto>.Fail(error!.Value.GetDescription());
        }

        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return ApiResponse<LoanDto>.Fail("You cannot apply after leaving the company.");
        }

        var existing = await _loans.GetByEmployeeIdAsync(employee.Id, ct);
        if (existing.Any(l => l.Status == LoanStatus.PendingApproval))
        {
            return ApiResponse<LoanDto>.Fail(ResponseMessage.LoanRequestAlreadyPending.GetDescription());
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        var loan = LoanRecord.Create(employee.CompanyId, employee.Id, request.LoanType, request.PrincipalAmount,
            request.TenureMonths, request.Reason.Trim(), today);
        await _loans.AddAsync(loan, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var saved = await _loans.GetWithSchedulesAsync(loan.Id, ct);
        return ApiResponse<LoanDto>.Success(LoanDto.From(saved!, true), ResponseMessage.LoanApplied.GetDescription());
    }
}

/// <summary>Handler for <see cref="ApproveLoanCommand"/> and <see cref="RejectLoanCommand"/>.</summary>
public class ReviewLoanCommandHandler :
    IRequestHandler<ApproveLoanCommand, ApiResponse<LoanDto>>,
    IRequestHandler<RejectLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly SelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewLoanCommandHandler(ILoanRepository loans, SelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _loans = loans;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ApproveLoanCommand request, CancellationToken ct)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, ct);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        if (request.DisbursementDate < loan.DisbursementDate.AddMonths(-1) || request.DisbursementDate > loan.DisbursementDate.AddMonths(6))
        {
            return ApiResponse<LoanDto>.Fail("Choose a payout date.",
                new List<FieldError> { new("disbursementDate", "Pay out within six months of the request.") });
        }

        loan.Approve(await _self.CurrentUserIdAsync(ct), request.DisbursementDate);
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(ct);
        var saved = await _loans.GetWithSchedulesAsync(loan.Id, ct);
        return ApiResponse<LoanDto>.Success(LoanDto.From(saved!, true), ResponseMessage.LoanApproved.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(RejectLoanCommand request, CancellationToken ct)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, ct);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        loan.Reject(await _self.CurrentUserIdAsync(ct), request.Reason.Trim());
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(ct);
        return ApiResponse<LoanDto>.Success(LoanDto.From(loan, true), ResponseMessage.LoanRejected.GetDescription());
    }

    private async Task<(LoanRecord? Loan, string? Error)> LoadPendingAsync(int id, CancellationToken ct)
    {
        var loan = await _loans.GetWithSchedulesAsync(id, ct);
        if (loan == null)
        {
            return (null, ResponseMessage.LoanNotFound.GetDescription());
        }

        if (loan.Status != LoanStatus.PendingApproval)
        {
            return (null, ResponseMessage.LoanNotPending.GetDescription());
        }

        var (me, _) = await _self.ResolveAsync(ct);
        if (me != null && me.Id == loan.EmployeeId)
        {
            return (null, ResponseMessage.CannotReviewOwnRequest.GetDescription());
        }

        return (loan, null);
    }
}
