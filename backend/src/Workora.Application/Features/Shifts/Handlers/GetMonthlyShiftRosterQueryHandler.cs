using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="GetMonthlyShiftRosterQuery"/>.
/// </summary>
public class GetMonthlyShiftRosterQueryHandler : IRequestHandler<GetMonthlyShiftRosterQuery, ApiResponse<IReadOnlyList<EmployeeRosterDto>>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMonthlyShiftRosterQueryHandler"/> class.
    /// </summary>
    public GetMonthlyShiftRosterQueryHandler(IShiftRepository shiftRepository, ITenantContext tenantContext)
    {
        _shiftRepository = shiftRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeRosterDto>>> Handle(GetMonthlyShiftRosterQuery request, CancellationToken cancellationToken)
    {
        if (request.Month is < 1 or > 12 || request.Year is < 2000 or > 2100)
        {
            return ApiResponse<IReadOnlyList<EmployeeRosterDto>>.Fail("Choose a valid month.");
        }

        var companyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        if (!companyId.HasValue)
        {
            return ApiResponse<IReadOnlyList<EmployeeRosterDto>>.Fail("Choose a company.");
        }

        var start = new DateOnly(request.Year, request.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var assignments = await _shiftRepository.GetRosterAsync(companyId.Value, start, end, cancellationToken);

        var rows = assignments.Select(a => new EmployeeRosterDto
        {
            AssignmentId = a.Id,
            EmployeeId = a.EmployeeId,
            EmployeeUuid = a.Employee.Uuid,
            EmployeeCode = a.Employee.EmployeeCode,
            EmployeeName = $"{a.Employee.FirstName} {a.Employee.LastName}".Trim(),
            DepartmentName = a.Employee.Department?.Name,
            ShiftId = a.ShiftId,
            ShiftName = a.Shift.Name,
            ShiftCode = a.Shift.Code,
            StartTime = a.Shift.StartTime,
            EndTime = a.Shift.EndTime,
            SpansMidnight = a.Shift.SpansMidnight,
            EffectiveFrom = a.EffectiveFrom,
            EffectiveTo = a.EffectiveTo,
        }).ToList();

        return ApiResponse<IReadOnlyList<EmployeeRosterDto>>.Success(rows, ResponseMessage.ShiftRosterRetrieved.GetDescription());
    }
}
