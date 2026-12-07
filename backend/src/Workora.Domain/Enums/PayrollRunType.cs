namespace Workora.Domain.Enums;

/// <summary>
/// A company's monthly payroll, or a correction to one already locked.
/// </summary>
public enum PayrollRunType
{
    /// <summary>The month's payroll, calculated from salaries, attendance and leave (one per company and month).</summary>
    Regular = 1,

    /// <summary>An adjustment run correcting a locked month: payslips made of the lines entered.</summary>
    OffCycle = 2,
}
