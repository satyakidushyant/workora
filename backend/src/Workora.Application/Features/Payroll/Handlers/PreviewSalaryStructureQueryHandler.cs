using MediatR;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Works out a full 30-day month for the basic, as payroll would.</summary>
public class PreviewSalaryStructureQueryHandler : IRequestHandler<PreviewSalaryStructureQuery, ApiResponse<SalaryPreviewDto>>
{
    private const int Days = 30;

    /// <inheritdoc />
    public Task<ApiResponse<SalaryPreviewDto>> Handle(PreviewSalaryStructureQuery request, CancellationToken cancellationToken)
    {
        var components = (request.Components ?? Array.Empty<CreateSalaryComponentDto>())
            .Select(c => new PayrollCalculator.ComponentInput(c.Name.Trim(), c.Code.Trim().ToUpperInvariant(), c.Type, c.CalculationType, c.DefaultValue, c.Formula,
                c.IsPfWage ?? false, c.IsEsiWage ?? true));
        var result = PayrollCalculator.Calculate(request.MonthlyBasic, components, Days, Days);
        var lines = result.Lines.Select(l => new SalaryPreviewLineDto(l.Name, l.Code, l.Type, l.Amount)).ToList();
        return Task.FromResult(ApiResponse<SalaryPreviewDto>.Success(
            new SalaryPreviewDto(lines, result.Gross, result.Deductions, result.Net, result.PfWages, result.EsiWages), PayFormulaMessages.Previewed));
    }
}
