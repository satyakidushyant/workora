namespace Workora.Domain.Enums;

/// <summary>
/// How a loan was closed before its schedule ran out.
/// </summary>
public enum LoanClosureKind
{
    /// <summary>
    /// The employee repaid what was left in one go (foreclosure).
    /// </summary>
    PaidOff = 1,

    /// <summary>
    /// The company waived what was left.
    /// </summary>
    WrittenOff = 2
}
