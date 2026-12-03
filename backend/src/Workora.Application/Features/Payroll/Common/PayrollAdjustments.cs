using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Adds approved expense reimbursements and due loan instalments to a calculated payslip. Reimbursements are paid
/// in full as an earning; instalments are recovered oldest first, as a deduction, for as long as the take-home pay
/// covers them. An instalment that does not fit stays due for a later payroll.
/// </summary>
public static class PayrollAdjustments
{
    /// <summary>Payslip line code for expense reimbursements.</summary>
    public const string ReimbursementCode = "REIMB";

    /// <summary>Payslip line code for loan repayments.</summary>
    public const string LoanCode = "LOAN";

    /// <summary>Payslip line name for expense reimbursements.</summary>
    public const string ReimbursementName = "Expense reimbursement";

    /// <summary>Payslip line name for loan repayments.</summary>
    public const string LoanName = "Loan repayment";

    /// <summary>An approved claim waiting to be paid.</summary>
    public sealed record PayableClaim(int Id, decimal Amount);

    /// <summary>An unpaid loan instalment, due on or before the payroll month's end.</summary>
    public sealed record DueInstalment(int Id, DateOnly DueDate, decimal Amount);

    /// <summary>The payslip totals after the adjustments, and what was included.</summary>
    public sealed record Outcome(
        decimal Gross,
        decimal Deductions,
        decimal Net,
        decimal Reimbursement,
        decimal LoanRecovery,
        IReadOnlyList<int> ClaimIds,
        IReadOnlyList<int> InstalmentIds)
    {
        /// <summary>The extra payslip lines (none when nothing was included).</summary>
        public IReadOnlyList<PayrollCalculator.Line> Lines
        {
            get
            {
                var lines = new List<PayrollCalculator.Line>();
                if (Reimbursement > 0)
                {
                    lines.Add(new PayrollCalculator.Line(ReimbursementName, ReimbursementCode, ComponentType.Earning, Reimbursement));
                }

                if (LoanRecovery > 0)
                {
                    lines.Add(new PayrollCalculator.Line(LoanName, LoanCode, ComponentType.Deduction, LoanRecovery));
                }

                return lines;
            }
        }
    }

    /// <summary>
    /// Applies the claims and instalments to a payslip's salary totals.
    /// </summary>
    public static Outcome Apply(
        decimal gross,
        decimal deductions,
        decimal net,
        IEnumerable<PayableClaim> claims,
        IEnumerable<DueInstalment> instalments)
    {
        var claimList = claims.Where(c => c.Amount > 0).OrderBy(c => c.Id).ToList();
        var reimbursement = claimList.Sum(c => c.Amount);
        var available = net + reimbursement;

        var recovered = 0m;
        var instalmentIds = new List<int>();
        foreach (var emi in instalments.OrderBy(i => i.DueDate).ThenBy(i => i.Id))
        {
            if (emi.Amount <= 0)
            {
                continue;
            }

            if (recovered + emi.Amount > available)
            {
                break;
            }

            recovered += emi.Amount;
            instalmentIds.Add(emi.Id);
        }

        return new Outcome(
            gross + reimbursement,
            deductions + recovered,
            net + reimbursement - recovered,
            reimbursement,
            recovered,
            claimList.Select(c => c.Id).ToList(),
            instalmentIds);
    }

    /// <summary>
    /// Works back from a payslip's totals to its salary before adjustments.
    /// </summary>
    public static (decimal Gross, decimal Deductions, decimal Net) Unadjusted(
        decimal gross, decimal deductions, decimal net, decimal reimbursement, decimal loanRecovery) =>
        (gross - reimbursement, deductions - loanRecovery, net - reimbursement + loanRecovery);
}
