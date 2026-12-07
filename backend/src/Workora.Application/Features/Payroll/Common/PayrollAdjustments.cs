using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Adds approved overtime, approved expense reimbursements and due loan instalments to a calculated payslip.
/// Overtime and reimbursements are paid in full as earnings; instalments are recovered oldest first, as a deduction,
/// for as long as the take-home pay covers them. An instalment that does not fit stays due for a later payroll.
/// </summary>
public static class PayrollAdjustments
{
    /// <summary>Payslip line code for overtime pay.</summary>
    public const string OvertimeCode = "OT";

    /// <summary>Payslip line code for expense reimbursements.</summary>
    public const string ReimbursementCode = "REIMB";

    /// <summary>Payslip line code for loan repayments.</summary>
    public const string LoanCode = "LOAN";

    /// <summary>Payslip code of paid-out leave.</summary>
    public const string EncashmentCode = "LENC";

    /// <summary>Payslip line name for overtime pay.</summary>
    public const string OvertimeName = "Overtime";

    /// <summary>Payslip line name for expense reimbursements.</summary>
    public const string ReimbursementName = "Expense reimbursement";

    /// <summary>Payslip line name for loan repayments.</summary>
    public const string LoanName = "Loan repayment";

    /// <summary>Payslip name of paid-out leave.</summary>
    public const string EncashmentName = "Leave encashment";

    /// <summary>Payslip code of salary arrears.</summary>
    public const string ArrearsCode = "ARREAR";

    /// <summary>Payslip name of salary arrears.</summary>
    public const string ArrearsName = "Salary arrears";

    /// <summary>Overtime is paid at twice the ordinary hourly rate.</summary>
    public const decimal OvertimeMultiplier = 2m;

    /// <summary>Working days in a month for the ordinary daily rate.</summary>
    public const decimal WorkingDaysPerMonth = 26m;

    /// <summary>Working hours in a day for the ordinary hourly rate.</summary>
    public const decimal WorkingHoursPerDay = 8m;

    /// <summary>Approved overtime waiting to be paid.</summary>
    public sealed record PayableOvertime(int Id, decimal Hours);

    /// <summary>An approved claim waiting to be paid.</summary>
    public sealed record PayableClaim(int Id, decimal Amount);

    /// <summary>An approved leave encashment not yet paid.</summary>
    public sealed record PayableEncashment(int Id, decimal Days);

    /// <summary>Salary arrears not yet paid.</summary>
    public sealed record PayableArrear(int Id, decimal Amount);

    /// <summary>An unpaid loan instalment, due on or before the payroll month's end.</summary>
    public sealed record DueInstalment(int Id, DateOnly DueDate, decimal Amount);

    /// <summary>The payslip totals after the adjustments, and what was included.</summary>
    public sealed record Outcome(
        decimal Gross,
        decimal Deductions,
        decimal Net,
        decimal OvertimePay,
        decimal Reimbursement,
        decimal LoanRecovery,
        IReadOnlyDictionary<int, decimal> OvertimeAmounts,
        IReadOnlyList<int> ClaimIds,
        IReadOnlyList<int> InstalmentIds,
        decimal EncashmentPay = 0m,
        IReadOnlyDictionary<int, decimal>? EncashmentAmounts = null,
        decimal ArrearsPay = 0m,
        IReadOnlyList<int>? ArrearIds = null)
    {
        /// <summary>The extra payslip lines (none when nothing was included).</summary>
        public IReadOnlyList<PayrollCalculator.Line> Lines
        {
            get
            {
                var lines = new List<PayrollCalculator.Line>();
                if (OvertimePay > 0)
                {
                    lines.Add(new PayrollCalculator.Line(OvertimeName, OvertimeCode, ComponentType.Earning, OvertimePay));
                }

                if (EncashmentPay > 0)
                {
                    lines.Add(new PayrollCalculator.Line(EncashmentName, EncashmentCode, ComponentType.Earning, EncashmentPay));
                }

                if (ArrearsPay > 0)
                {
                    lines.Add(new PayrollCalculator.Line(ArrearsName, ArrearsCode, ComponentType.Earning, ArrearsPay));
                }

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

    /// <summary>Overtime pay for <paramref name="hours"/>: <paramref name="rate"/> × basic ÷ 26 days ÷ 8 hours, per hour.</summary>
    public static decimal OvertimeAmount(decimal monthlyBasic, decimal hours, decimal rate = OvertimeMultiplier)
    {
        if (monthlyBasic <= 0 || hours <= 0)
        {
            return 0m;
        }

        var hourly = monthlyBasic / WorkingDaysPerMonth / WorkingHoursPerDay;
        return Math.Round(hourly * rate * hours, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Applies overtime, claims and instalments to a payslip's salary totals. <paramref name="monthlyBasic"/> prices
    /// the overtime at <paramref name="overtimeRate"/> times the hourly basic (the company's setting).
    /// </summary>
    /// <summary>Pay for <paramref name="days"/> of encashed leave: basic ÷ 26 working days, per day.</summary>
    public static decimal EncashmentAmount(decimal monthlyBasic, decimal days)
    {
        if (monthlyBasic <= 0 || days <= 0)
        {
            return 0m;
        }

        return Math.Round(monthlyBasic / WorkingDaysPerMonth * days, 2, MidpointRounding.AwayFromZero);
    }

    public static Outcome Apply(
        decimal gross,
        decimal deductions,
        decimal net,
        IEnumerable<PayableClaim> claims,
        IEnumerable<DueInstalment> instalments,
        IEnumerable<PayableOvertime>? overtime = null,
        decimal monthlyBasic = 0m,
        decimal overtimeRate = OvertimeMultiplier,
        IEnumerable<PayableEncashment>? encashments = null,
        IEnumerable<PayableArrear>? arrears = null)
    {
        var arrearList = (arrears ?? Array.Empty<PayableArrear>()).Where(a => a.Amount > 0).OrderBy(a => a.Id).ToList();
        var arrearsPay = arrearList.Sum(a => a.Amount);
        var encashmentAmounts = new Dictionary<int, decimal>();
        foreach (var e in (encashments ?? Array.Empty<PayableEncashment>()).OrderBy(e => e.Id))
        {
            var amount = EncashmentAmount(monthlyBasic, e.Days);
            if (amount > 0)
            {
                encashmentAmounts[e.Id] = amount;
            }
        }

        var encashmentPay = encashmentAmounts.Values.Sum();
        var overtimeAmounts = new Dictionary<int, decimal>();
        foreach (var ot in (overtime ?? Array.Empty<PayableOvertime>()).OrderBy(o => o.Id))
        {
            var amount = OvertimeAmount(monthlyBasic, ot.Hours, overtimeRate);
            if (amount > 0)
            {
                overtimeAmounts[ot.Id] = amount;
            }
        }

        var overtimePay = overtimeAmounts.Values.Sum();
        var claimList = claims.Where(c => c.Amount > 0).OrderBy(c => c.Id).ToList();
        var reimbursement = claimList.Sum(c => c.Amount);
        var available = net + overtimePay + encashmentPay + arrearsPay + reimbursement;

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
            gross + overtimePay + encashmentPay + arrearsPay + reimbursement,
            deductions + recovered,
            net + overtimePay + encashmentPay + arrearsPay + reimbursement - recovered,
            overtimePay,
            reimbursement,
            recovered,
            overtimeAmounts,
            claimList.Select(c => c.Id).ToList(),
            instalmentIds,
            encashmentPay,
            encashmentAmounts,
            arrearsPay,
            arrearList.Select(a => a.Id).ToList());
    }
}
