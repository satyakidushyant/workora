using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>A previewed payslip line.</summary>
public sealed record SalaryPreviewLineDto(string Name, string Code, ComponentType Type, decimal Amount);

/// <summary>A full month's pay for a basic under a structure.</summary>
public sealed record SalaryPreviewDto(IReadOnlyList<SalaryPreviewLineDto> Lines, decimal Gross, decimal Deductions, decimal Net, decimal PfWages, decimal EsiWages);
