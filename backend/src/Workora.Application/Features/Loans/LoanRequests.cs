using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans;

/// <summary>Lists the active company's loans.</summary>
public record GetLoansListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<LoanDto>>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public LoanStatus? Status { get; init; }
}

/// <summary>Gets one loan with its schedule.</summary>
public record GetLoanByIdQuery(int Id) : IRequest<ApiResponse<LoanDto>>;

/// <summary>Gets the signed-in employee's loans with their schedules.</summary>
public record GetMyLoansQuery : IRequest<ApiResponse<IReadOnlyList<LoanDto>>>;

/// <summary>The signed-in employee asks for a loan or salary advance.</summary>
public record ApplyForLoanCommand(LoanType LoanType, decimal PrincipalAmount, int TenureMonths, string Reason) : IRequest<ApiResponse<LoanDto>>;

/// <summary>Approves a pending loan; <c>DisbursementDate</c> is when the money is paid out.</summary>
public record ApproveLoanCommand(int Id, DateOnly DisbursementDate) : IRequest<ApiResponse<LoanDto>>;

/// <summary>Rejects a pending loan.</summary>
public record RejectLoanCommand(int Id, string Reason) : IRequest<ApiResponse<LoanDto>>;

/// <summary>Body of the approve endpoint.</summary>
public record ApproveLoanRequest(DateOnly DisbursementDate);

/// <summary>Body of the reject endpoint.</summary>
public record RejectLoanRequest(string Reason);

/// <summary>Limits on loan requests.</summary>
public static class LoanLimits
{
    /// <summary>Largest amount that can be requested.</summary>
    public const decimal MaxPrincipal = 1000000m;

    /// <summary>Longest repayment period in months.</summary>
    public const int MaxTenureMonths = 60;
}

/// <summary>Validates <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandValidator : AbstractValidator<ApplyForLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ApplyForLoanCommandValidator()
    {
        RuleFor(x => x.LoanType).IsInEnum().WithMessage("Choose a loan type.");
        RuleFor(x => x.PrincipalAmount).GreaterThan(0).WithMessage("Enter the amount you need.")
            .LessThanOrEqualTo(LoanLimits.MaxPrincipal).WithMessage("The most you can ask for is 10,00,000.");
        RuleFor(x => x.TenureMonths).InclusiveBetween(1, LoanLimits.MaxTenureMonths).WithMessage("Repay over 1 to 60 months.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say what the loan is for.").MaximumLength(500);
    }
}

/// <summary>Validates <see cref="RejectLoanCommand"/>.</summary>
public class RejectLoanCommandValidator : AbstractValidator<RejectLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public RejectLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Give a reason.").MaximumLength(500);
    }
}

/// <summary>Validates <see cref="ApproveLoanCommand"/>.</summary>
public class ApproveLoanCommandValidator : AbstractValidator<ApproveLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ApproveLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.DisbursementDate).NotEmpty().WithMessage("Choose when the money is paid out.");
    }
}
