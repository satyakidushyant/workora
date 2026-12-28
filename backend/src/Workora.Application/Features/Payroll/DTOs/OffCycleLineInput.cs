using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// One adjustment on an off-cycle run: an amount paid to (earning) or recovered from (deduction) an employee.
/// </summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="Name">What it is, e.g. "Arrears for March" (shown on the payslip).</param>
/// <param name="Type">Earning or deduction.</param>
/// <param name="Amount">The amount, more than zero.</param>
public sealed record OffCycleLineInput(Guid EmployeeId, string Name, ComponentType Type, decimal Amount);
